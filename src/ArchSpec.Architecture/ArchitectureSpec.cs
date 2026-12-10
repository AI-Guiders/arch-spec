using AIGuiders.Platform.Modeling.Core.Identity;
using AIGuiders.Platform.Modeling.Language.Parse;
using AIGuiders.Platform.Modeling.Language.Parse.Core;
using AIGuiders.Platform.Modeling.Language.Parse.Document;
using AIGuiders.Platform.Modeling.Language.Parse.Lexing;
using AIGuiders.Platform.Modeling.Language.Parse.Project;
using AIGuiders.Platform.Modeling.Language.Parse.Syntax;
using Microsoft.FSharp.Collections;
using Microsoft.FSharp.Core;

namespace ArchSpec.Architecture;

public interface IArchitectureSpecCompiler
{
    LanguageAlphabet LoadLanguage(string? languagePath = null);
    ArchitectureSpec CompileFile(string specOrProjectPath, string? languagePath = null);
    ArchitectureSpec CompileText(string logicalPath, string specText, string? languagePath = null);
    ArchitectureSpec FromCompilation(CompilationResult result, string fallbackName = "architecture");
}

public sealed class ArchitectureSpecCompiler(
    ILanguageWorkspaceSource workspaceSource,
    string? defaultLanguagePath = null) : IArchitectureSpecCompiler
{
    private readonly ILanguageWorkspaceSource _workspace =
        workspaceSource ?? throw new ArgumentNullException(nameof(workspaceSource));

    public string DefaultLanguagePath =>
        string.IsNullOrWhiteSpace(defaultLanguagePath)
            ? Path.Combine(AppContext.BaseDirectory, "specs", "architecture.lang")
            : defaultLanguagePath;

    public LanguageAlphabet LoadLanguage(string? languagePath = null)
    {
        var path = string.IsNullOrWhiteSpace(languagePath) ? DefaultLanguagePath : languagePath;
        var textOpt = _workspace.TryReadText(path);
        if (textOpt is null || !FSharpOption<string>.get_IsSome(textOpt))
            throw new FileNotFoundException($"Architecture language definition not found: '{path}'.", path);

        return LanguageDefinition.parse(textOpt.Value);
    }

    public ArchitectureSpec CompileFile(string specOrProjectPath, string? languagePath = null)
    {
        var alphabet = LoadLanguage(languagePath);
        var defaultOpts = LanguageCompileOptionsModule.defaultFor(alphabet);
        var opts = new LanguageCompileOptions(false, defaultOpts.ProjectOptions, defaultOpts.Grammars);

        if (_workspace.DirectoryExists(specOrProjectPath)
            || specOrProjectPath.EndsWith(".asproj", StringComparison.OrdinalIgnoreCase))
        {
            var projectTarget = _workspace.FileExists(specOrProjectPath) || _workspace.DirectoryExists(specOrProjectPath)
                ? specOrProjectPath
                : Path.GetFullPath(specOrProjectPath);
            var projectDir = _workspace.DirectoryExists(projectTarget)
                ? projectTarget
                : Path.GetDirectoryName(projectTarget)!;

            if (!_workspace.DirectoryExists(projectDir))
                throw new DirectoryNotFoundException($"ASpec project directory not found: '{projectDir}'.");

            var projResult = LanguageCompiler.compileProjectWithSource(
                _workspace,
                alphabet,
                UnitProjectorRegistryModule.core,
                opts,
                projectDir);

            return FromCompilation(projResult, Path.GetFileNameWithoutExtension(projectTarget));
        }

        var lookupPath = _workspace.FileExists(specOrProjectPath)
            ? specOrProjectPath
            : Path.GetFullPath(specOrProjectPath);

        var textOpt = _workspace.TryReadText(lookupPath);
        if (textOpt is null || !FSharpOption<string>.get_IsSome(textOpt))
            throw new FileNotFoundException($"Architecture spec not found: '{lookupPath}'.", lookupPath);

        var result = LanguageCompiler.compileInMemory(
            alphabet,
            UnitProjectorRegistryModule.core,
            opts,
            [Tuple.Create(lookupPath, textOpt.Value)]);

        return FromCompilation(result, Path.GetFileNameWithoutExtension(lookupPath));
    }

    public ArchitectureSpec CompileText(string logicalPath, string specText, string? languagePath = null)
    {
        var alphabet = LoadLanguage(languagePath);
        var defaultOpts = LanguageCompileOptionsModule.defaultFor(alphabet);
        var opts = new LanguageCompileOptions(false, defaultOpts.ProjectOptions, defaultOpts.Grammars);

        var result = LanguageCompiler.compileInMemory(
            alphabet,
            UnitProjectorRegistryModule.core,
            opts,
            [Tuple.Create(logicalPath, specText)]);

        return FromCompilation(result, Path.GetFileNameWithoutExtension(logicalPath));
    }

    private static T? UnwrapOption<T>(FSharpOption<T>? opt) where T : class =>
        opt is not null && FSharpOption<T>.get_IsSome(opt) ? opt.Value : null;

    public ArchitectureSpec FromCompilation(CompilationResult result, string fallbackName = "architecture")
    {
        var archUnits = result.Units
            .Where(u =>
            {
                var kind = UnwrapOption(u.Kind);
                return !string.Equals(kind, "project", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(kind, "texts", StringComparison.OrdinalIgnoreCase);
            })
            .ToArray();

        var primaryUnit = archUnits.FirstOrDefault(u =>
            string.Equals(UnwrapOption(u.Kind), "system", StringComparison.OrdinalIgnoreCase))
            ?? archUnits.LastOrDefault();

        var layers = new List<LayerDef>();
        var descriptions = new Dictionary<LayerId, string>();
        var allowDocs = new Dictionary<(LayerId From, LayerId To), string>();
        var denyDocs = new Dictionary<(LayerId From, LayerId To), string>();
        var defaultPolicy = Allowance.Allow;
        var noCycles = new List<LayerId>();
        var colorBy = ColorByAxis.Role;
        string? paletteId = null;
        string? ns = null;
        var name = fallbackName;
        var diagnostics = result.Diagnostics.ToList();
        string? currentUnitGroup = null;
        var layersDecl = CreateLayersDeclaration(layers, descriptions, () => currentUnitGroup);

        foreach (var unit in archUnits)
        {
            var env = UnwrapOption(unit.Envelope);
            if (env is null)
                continue;

            currentUnitGroup = archUnits.Length > 1 ? DeriveUnitGroup(env.Id) : null;

            if (ReferenceEquals(unit, primaryUnit))
            {
                name = env.Id;
                ns = UnwrapOption(env.Namespace);
            }

            var tree = UnwrapOption(unit.Tree);
            var docsByNodeId = tree is not null
                ? SurfaceAst.collectLeadingDocs(tree.Root)
                : new Dictionary<Identity<SyntaxNode, NumericId>, string>();

            foreach (var blk in env.View.Blocks)
            {
                try
                {
                    var kw = blk.Opener.Keyword.Trim().ToLowerInvariant();
                    switch (kw)
                    {
                        case "layers":
                        case "layer":
                            Construct.projectAst(
                                layersDecl,
                                FSharpOption<string>.Some("layer"),
                                "id",
                                kw == "layer"
                                    ? [SurfaceAstNode.NewBlockDeclaration(blk)]
                                    : blk.Members);
                            break;

                        case "allow":
                        case "deny":
                            var targetDocs = kw == "allow" ? allowDocs : denyDocs;
                            docsByNodeId.TryGetValue(blk.Id, out var blockDoc);
                            CollectEdgeDocs(blk.Members, blockDoc, docsByNodeId, targetDocs);
                            break;

                        case "invariants":
                            var invView = UnitGrammar.view(blk.Members);
                            foreach (var prop in invView.Properties)
                            {
                                var key = prop.Key.Trim().ToLowerInvariant();
                                if (key == "default")
                                {
                                    var rawPolicy = PipeTable.unquote(prop.ValueText).Trim().ToLowerInvariant();
                                    if (rawPolicy == "deny")
                                        defaultPolicy = Allowance.Deny;
                                    else if (rawPolicy == "allow")
                                        defaultPolicy = Allowance.Allow;
                                    else
                                    {
                                        var diag = new LanguageDiagnostic(
                                            new SourceSpan(0, 0, 0, 0),
                                            $"Invalid invariants.default '{prop.ValueText}'. Expected 'allow' or 'deny'.",
                                            LanguageDiagnosticSeverity.Error,
                                            FSharpOption<string>.Some("ARCH006"));
                                        diagnostics.Add(new CompiledUnitDiagnostic(unit.Path, diag));
                                    }
                                }
                                else if (key == "no_cycles")
                                {
                                    noCycles.AddRange(ExtractValueItems(prop).Select(s => new LayerId(s)));
                                }
                            }
                            break;

                        case "colors":
                        case "connect":
                            var cView = UnitGrammar.view(blk.Members);
                            foreach (var prop in cView.Properties)
                            {
                                var k = prop.Key.Trim().ToLowerInvariant();
                                var v = PipeTable.unquote(prop.ValueText).Trim();
                                if (k == "by")
                                {
                                    switch (v.ToLowerInvariant())
                                    {
                                        case "role": colorBy = ColorByAxis.Role; break;
                                        case "kind": colorBy = ColorByAxis.Kind; break;
                                        case "group": colorBy = ColorByAxis.Group; break;
                                        case "layer": colorBy = ColorByAxis.Layer; break;
                                        default:
                                            var diag = new LanguageDiagnostic(
                                                new SourceSpan(0, 0, 0, 0),
                                                $"Invalid colors.by '{v}'. Expected: role | kind | group | layer.",
                                                LanguageDiagnosticSeverity.Error,
                                                FSharpOption<string>.Some("ARCH007"));
                                            diagnostics.Add(new CompiledUnitDiagnostic(unit.Path, diag));
                                            break;
                                    }
                                }
                                else if (k == "palette")
                                {
                                    paletteId = v;
                                }
                            }
                            foreach (var clause in cView.Clauses)
                            {
                                if (clause.Kind is ClauseKind.UseClause uc && string.Equals(uc.kind, "palette", StringComparison.OrdinalIgnoreCase))
                                    paletteId = uc.target;
                            }
                            break;
                    }
                }
                catch (LanguageParseException ex)
                {
                    var diag = new LanguageDiagnostic(
                        new SourceSpan(0, 0, 0, 0),
                        ex.Message,
                        ex.Severity,
                        FSharpOption<string>.Some(ex.Code));
                    diagnostics.Add(new CompiledUnitDiagnostic(unit.Path, diag));
                }
            }
        }

        var allowRules = new List<ArchEdgeRule>();
        var denyRules = new List<ArchEdgeRule>();

        foreach (var edge in result.WiringGraph.Edges)
        {
            if (edge.Kind != WiringEdgeKind.Flow)
                continue;

            var scopeName = UnwrapOption(edge.Scope)?.Path.Text ?? "";
            var from = new LayerId(edge.From.Path.Text);
            var to = new LayerId(edge.To.Path.Text);

            if (string.Equals(scopeName, "allow", StringComparison.OrdinalIgnoreCase))
            {
                allowDocs.TryGetValue((from, to), out var doc);
                allowRules.Add(new ArchEdgeRule(from, to, Allowance.Allow, doc));
            }
            else if (string.Equals(scopeName, "deny", StringComparison.OrdinalIgnoreCase))
            {
                denyDocs.TryGetValue((from, to), out var doc);
                denyRules.Add(new ArchEdgeRule(from, to, Allowance.Deny, doc));
            }
        }

        foreach (var unit in result.Units)
        {
            if (UnwrapOption(unit.Payload) is TextsDocument textsDoc)
            {
                foreach (var binding in textsDoc.Bindings)
                {
                    if (string.IsNullOrWhiteSpace(binding.Label))
                        continue;
                    var targetId = binding.Target.LeafName;
                    if (!string.IsNullOrWhiteSpace(targetId))
                        descriptions[new LayerId(targetId)] = binding.Label.Trim();
                }
            }
        }

        var legendTexts = LoadLegendTexts(result);
        var paletteColors = LoadPaletteColors(result, paletteId, diagnostics, primaryUnit?.Path ?? fallbackName, _workspace);

        var spec = new ArchitectureSpec(
            name,
            ns,
            layers,
            allowRules,
            denyRules,
            defaultPolicy,
            noCycles,
            diagnostics,
            descriptions,
            new ColorsPolicy(colorBy, paletteId ?? "arch_default"),
            paletteColors,
            legendTexts);

        var unitPath = primaryUnit?.Path ?? fallbackName;
        var lawDiags = ArchitectureInvariantLaws.Evaluate(spec, unitPath);
        if (lawDiags.Count == 0)
            return spec;

        return spec with { Diagnostics = [.. diagnostics, .. lawDiags] };
    }

    private static string? DeriveUnitGroup(string unitId)
    {
        if (string.IsNullOrWhiteSpace(unitId))
            return null;
        var last = unitId.Split('.', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        if (string.IsNullOrWhiteSpace(last))
            return null;
        return char.ToUpperInvariant(last[0]) + (last.Length > 1 ? last[1..] : "");
    }

    private static Construct.Declaration<LayerDef> CreateLayersDeclaration(
        List<LayerDef> sink,
        Dictionary<LayerId, string> descriptions,
        Func<string?> getUnitGroupFallback)
    {
        var vocab = ListModule.OfSeq(["id", "kind", "pattern", "group", "role", "description", "summary", "label"]);
        var cellsToRow = FuncConvert.FromFunc<FSharpMap<string, string>, LayerDef>(map =>
        {
            var idRaw = Construct.requireCell(map, "layers", "<layer>", "id");
            var kindRaw = UnwrapOption(Construct.tryCell(map, "kind")) ?? "assembly";
            var patternRaw = Construct.requireCell(map, "layers", idRaw, "pattern");
            var patterns = PipeTable.splitCsv(patternRaw);

            var layerId = new LayerId(idRaw);
            var desc = UnwrapOption(Construct.tryCell(map, "description"))
                ?? UnwrapOption(Construct.tryCell(map, "summary"))
                ?? UnwrapOption(Construct.tryCell(map, "label"));
            if (!string.IsNullOrWhiteSpace(desc))
                descriptions[layerId] = PipeTable.unquote(desc).Trim();

            var groupRaw = UnwrapOption(Construct.tryCell(map, "group"));
            var group = !string.IsNullOrWhiteSpace(groupRaw)
                ? PipeTable.unquote(groupRaw).Trim()
                : getUnitGroupFallback();

            var roleRaw = UnwrapOption(Construct.tryCell(map, "role"));
            var role = !string.IsNullOrWhiteSpace(roleRaw)
                ? PipeTable.unquote(roleRaw).Trim()
                : null;

            var kind = kindRaw.Trim().ToLowerInvariant() switch
            {
                "namespace" => LayerKind.Namespace,
                "external" => LayerKind.External,
                "api" => LayerKind.Api,
                _ => LayerKind.Assembly,
            };

            return new LayerDef(layerId, kind, patterns, group, role);
        });

        var constructRow = FuncConvert.FromAction<LayerDef>(sink.Add);
        return new Construct.Declaration<LayerDef>("layers", vocab, cellsToRow, constructRow);
    }

    private static IReadOnlyDictionary<string, string> LoadPaletteColors(
        CompilationResult result,
        string? requestedPaletteId,
        List<CompiledUnitDiagnostic> diagnostics,
        string primaryPath,
        ILanguageWorkspaceSource workspace)
    {
        ArchSpec.Execution.Parsing.ArchSpecParser.EnsureModuleParsersRegistered();

        var loadedPalettes = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        void TryRegisterEmbeddedPalette(string rawText)
        {
            var (kind, _) = ArchSpec.Modeling.Parse.Document.UnitSource.tryKindAndId(rawText);
            if (!string.Equals(kind, "palette", StringComparison.OrdinalIgnoreCase))
                return;

            var (id, props) = ArchSpec.Execution.Parsing.ArchSpecParser.ParsePaletteFile(rawText);
            loadedPalettes[id] = props;
        }

        foreach (var path in ArchSpec.Modeling.Parse.Document.UnitSource.embeddedUnitPaths())
        {
            var raw = ArchSpec.Modeling.Parse.Document.UnitSource.tryReadRaw(path);
            if (raw is not null && FSharpOption<string>.get_IsSome(raw))
                TryRegisterEmbeddedPalette(raw.Value);
        }

        foreach (var unit in result.Units)
        {
            var kind = UnwrapOption(unit.Kind);
            if (!string.Equals(kind, "palette", StringComparison.OrdinalIgnoreCase))
                continue;

            var env = UnwrapOption(unit.Envelope);
            if (env is null || !workspace.FileExists(unit.Path))
                continue;

            var textOpt = workspace.TryReadText(unit.Path);
            if (textOpt is null || !FSharpOption<string>.get_IsSome(textOpt))
                continue;

            try
            {
                var (id, props) = ArchSpec.Execution.Parsing.ArchSpecParser.ParsePaletteFile(textOpt.Value);
                loadedPalettes[id] = props;
            }
            catch (Exception ex)
            {
                diagnostics.Add(new CompiledUnitDiagnostic(
                    unit.Path,
                    new LanguageDiagnostic(new SourceSpan(0, 0, 0, 0), ex.Message, LanguageDiagnosticSeverity.Error, FSharpOption<string>.Some("ARCH008"))));
            }
        }

        if (!string.IsNullOrWhiteSpace(requestedPaletteId))
        {
            if (loadedPalettes.TryGetValue(requestedPaletteId, out var found))
                return found;

            diagnostics.Add(new CompiledUnitDiagnostic(
                primaryPath,
                new LanguageDiagnostic(
                    new SourceSpan(0, 0, 0, 0),
                    $"Palette '{requestedPaletteId}' is not found.",
                    LanguageDiagnosticSeverity.Error,
                    FSharpOption<string>.Some("ARCH008"))));
        }

        return loadedPalettes.TryGetValue("arch_default", out var std)
            ? std
            : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    private static IReadOnlyDictionary<string, string> LoadLegendTexts(CompilationResult result)
    {
        ArchSpec.Execution.Parsing.ArchSpecParser.EnsureModuleParsersRegistered();
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var culture = System.Globalization.CultureInfo.CurrentUICulture.Name;
        var embeddedTexts = new List<(string? Lang, IReadOnlyDictionary<string, string> Entries)>();

        foreach (var path in ArchSpec.Modeling.Parse.Document.UnitSource.embeddedUnitPaths())
        {
            var raw = ArchSpec.Modeling.Parse.Document.UnitSource.tryReadRaw(path);
            if (raw is null || !FSharpOption<string>.get_IsSome(raw))
                continue;

            var (kind, _) = ArchSpec.Modeling.Parse.Document.UnitSource.tryKindAndId(raw.Value);
            if (!string.Equals(kind, "texts", StringComparison.OrdinalIgnoreCase))
                continue;

            var doc = ArchSpec.Modeling.Parse.UnitProjector.projectAs<ArchSpec.Modeling.Parse.Texts.TextsDocument>(
                ArchSpec.Modeling.Parse.Syntax.ArchSpecModuleKind.Texts,
                raw.Value,
                FSharpOption<string>.None);

            var lang = UnwrapOption(doc.Language);
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in doc.Bindings)
            {
                if (!string.IsNullOrWhiteSpace(b.Label))
                    dict[b.Target.ToString()] = b.Label.Trim();
            }
            embeddedTexts.Add((lang, dict));
        }

        // Apply non-matching culture texts first, then matching culture texts on top
        foreach (var entry in embeddedTexts.OrderBy(e =>
                     !string.IsNullOrWhiteSpace(e.Lang)
                     && culture.StartsWith(e.Lang.Split('-', '_')[0], StringComparison.OrdinalIgnoreCase)
                         ? 1
                         : 0))
        {
            foreach (var kv in entry.Entries)
                map[kv.Key] = kv.Value;
        }

        foreach (var unit in result.Units)
        {
            if (UnwrapOption(unit.Payload) is TextsDocument textsDoc)
            {
                foreach (var b in textsDoc.Bindings)
                {
                    if (!string.IsNullOrWhiteSpace(b.Label))
                        map[b.Target.ToString()] = b.Label.Trim();
                }
            }
        }

        return map;
    }

    private static void CollectEdgeDocs(
        SurfaceAstNode[] members,
        string? blockDoc,
        IReadOnlyDictionary<Identity<SyntaxNode, NumericId>, string> docsByNodeId,
        Dictionary<(LayerId From, LayerId To), string> target)
    {
        foreach (var m in members)
        {
            if (m is SurfaceAstNode.FlowLinkDeclaration linkNode)
            {
                var link = linkNode.Item;
                var doc = docsByNodeId.TryGetValue(link.Id, out var lineDoc) ? lineDoc : blockDoc;
                if (!string.IsNullOrWhiteSpace(doc))
                    target[(new LayerId(link.FromNode), new LayerId(link.ToNode))] = doc;
            }
        }
    }

    private static IEnumerable<string> ExtractValueItems(PropertySyntax prop)
    {
        if (prop.Value is PropertyValueSyntax.BracketList bl)
            return bl.items.Select(i => PipeTable.unquote(i.Text)).Where(s => !string.IsNullOrWhiteSpace(s));
        if (prop.Value is PropertyValueSyntax.CommaList cl)
            return cl.items.Select(i => PipeTable.unquote(i.Text)).Where(s => !string.IsNullOrWhiteSpace(s));
        if (prop.Value is PropertyValueSyntax.StringLiteral sl)
        {
            var s = PipeTable.unquote(sl.Text);
            return string.IsNullOrWhiteSpace(s) ? [] : [s];
        }

        return PipeTable.splitBracketOrCommaItems(prop.ValueText);
    }
}

public static class ArchitectureInvariantLaws
{
    public static IReadOnlyList<CompiledUnitDiagnostic> Evaluate(ArchitectureSpec spec, string unitPath)
    {
        var diags = new List<CompiledUnitDiagnostic>();

        void AddError(string code, string message)
        {
            var d = new LanguageDiagnostic(
                new SourceSpan(0, 0, 0, 0),
                message,
                LanguageDiagnosticSeverity.Error,
                FSharpOption<string>.Some(code));
            diags.Add(new CompiledUnitDiagnostic(unitPath, d));
        }

        var layerIds = new HashSet<LayerId>();
        foreach (var layer in spec.Layers)
        {
            if (!layerIds.Add(layer.Id))
                AddError("ARCH001", $"Duplicate layer id '{layer.Id}'.");

            if (layer.Patterns.Length == 0 || layer.Patterns.All(string.IsNullOrWhiteSpace))
                AddError("ARCH002", $"Layer '{layer.Id}' must declare at least one pattern.");
        }

        if (spec.Layers.Count == 0)
            return diags;

        var allowSet = new HashSet<(LayerId From, LayerId To)>();
        foreach (var allow in spec.AllowRules)
        {
            if (!layerIds.Contains(allow.From))
                AddError("ARCH003", $"Unknown source layer '{allow.From}' in allow rule '{allow.From} -> {allow.To}'.");
            if (!layerIds.Contains(allow.To))
                AddError("ARCH003", $"Unknown target layer '{allow.To}' in allow rule '{allow.From} -> {allow.To}'.");
            allowSet.Add((allow.From, allow.To));
        }

        foreach (var deny in spec.DenyRules)
        {
            if (!layerIds.Contains(deny.From))
                AddError("ARCH003", $"Unknown source layer '{deny.From}' in deny rule '{deny.From} -> {deny.To}'.");
            if (!layerIds.Contains(deny.To))
                AddError("ARCH003", $"Unknown target layer '{deny.To}' in deny rule '{deny.From} -> {deny.To}'.");

            if (allowSet.Contains((deny.From, deny.To)))
                AddError("ARCH004", $"Contradictory rule: '{deny.From} -> {deny.To}' is declared in both allow and deny.");
        }

        foreach (var cycleLayer in spec.NoCycles)
        {
            if (!layerIds.Contains(cycleLayer))
                AddError("ARCH005", $"Unknown layer '{cycleLayer}' in invariants.no_cycles.");
        }

        return diags;
    }
}
