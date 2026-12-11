using AIGuiders.Platform.Modeling.Language.Parse;
using AIGuiders.Platform.Modeling.Language.Parse.Core;
using AIGuiders.Platform.Modeling.Language.Parse.Document;
using AIGuiders.Platform.Modeling.Language.Parse.Lexing;
using AIGuiders.Platform.Modeling.Language.Parse.Syntax;
using Microsoft.FSharp.Core;

namespace ArchSpec.Architecture;

public sealed record ArchboardInteractionRule(
    string Trigger,
    string Target,
    string Action);

public sealed record ArchboardFilterSpec(
    string Id,
    string Bind,
    string Column,
    string Label,
    string Widget);

public sealed record ArchboardLayoutSlot(
    string Id,
    int Weight);

public sealed record ArchboardCardSpec(
    string Id,
    string Title,
    string DiagramKind,
    string? Palette,
    string? InteractionId,
    IReadOnlyList<ArchboardInteractionRule> Interactions);

public sealed record ArchboardSpec(
    string Id,
    string Title,
    IReadOnlyList<string> ToolbarItems,
    IReadOnlyList<ArchboardFilterSpec> Filters,
    IReadOnlyList<ArchboardLayoutSlot> LayoutSlots,
    IReadOnlyList<ArchboardCardSpec> Cards,
    IReadOnlyDictionary<string, IReadOnlyList<ArchboardInteractionRule>> InteractionsByModule);

public static class ArchboardCompiler
{
    public static ArchboardSpec LoadEmbeddedPortal(IArchitectureSpecCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);

        var alphabet = compiler.LoadLanguage();
        var defaultOpts = LanguageCompileOptionsModule.defaultFor(alphabet);
        var opts = new LanguageCompileOptions(false, defaultOpts.ProjectOptions, defaultOpts.Grammars);

        var interactionText = ReadEmbeddedResource("stdlib/interactions/arch_default.as");
        var portalText = ReadEmbeddedResource("stdlib/archboard/portal.as");

        var files = new[]
        {
            Tuple.Create("stdlib/interactions/arch_default.as", interactionText),
            Tuple.Create("stdlib/archboard/portal.as", portalText),
        };

        var result = LanguageCompiler.compileInMemory(
            alphabet,
            UnitProjectorRegistryModule.core,
            opts,
            files);

        var errors = result.Diagnostics
            .Where(d => d.Diagnostic.Severity == LanguageDiagnosticSeverity.Error)
            .Select(d => $"{d.Path}: {d.Diagnostic.Message}")
            .ToArray();
        if (errors.Length > 0)
        {
            throw new InvalidOperationException("Failed to compile embedded archboard portal: " + string.Join("; ", errors));
        }

        return FromCompilation(result);
    }

    public static ArchboardSpec FromCompilation(CompilationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var interactionsByModule = new Dictionary<string, IReadOnlyList<ArchboardInteractionRule>>(StringComparer.OrdinalIgnoreCase);

        foreach (var unit in result.Units)
        {
            var kind = UnwrapOption(unit.Kind);
            var env = UnwrapOption(unit.Envelope);
            if (env is null || !string.Equals(kind, "interaction", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            interactionsByModule[env.Id] = ParseInteractionMembers(env.Body);
        }

        foreach (var unit in result.Units)
        {
            var kind = UnwrapOption(unit.Kind);
            var env = UnwrapOption(unit.Envelope);
            if (env is null || !string.Equals(kind, "archboard", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return ProjectArchboard(env, interactionsByModule);
        }

        throw new InvalidOperationException("No 'module archboard' found in compilation result.");
    }

    private static ArchboardSpec ProjectArchboard(
        UnitGrammar.UnitEnvelope env,
        IReadOnlyDictionary<string, IReadOnlyList<ArchboardInteractionRule>> interactionsByModule)
    {
        var title = env.Id;
        foreach (var prop in env.View.Properties)
        {
            if (string.Equals(prop.Key, "title", StringComparison.OrdinalIgnoreCase))
            {
                title = PipeTable.unquote(prop.ValueText).Trim();
            }
        }

        var toolbarItems = new List<string>();
        var filters = new List<ArchboardFilterSpec>();
        var layoutSlots = new List<ArchboardLayoutSlot>();
        var cards = new List<ArchboardCardSpec>();

        foreach (var blk in env.View.Blocks)
        {
            var kw = blk.Opener.Keyword.Trim().ToLowerInvariant();
            switch (kw)
            {
                case "toolbar":
                    foreach (var slot in ParseGridSlots(blk.Members))
                    {
                        toolbarItems.Add(slot.Id);
                    }
                    break;

                case "filters":
                    filters.AddRange(ParseFilterMembers(blk.Members));
                    break;

                case "layout":
                    layoutSlots.AddRange(ParseGridSlots(blk.Members));
                    break;

                case "card":
                    cards.Add(ParseCard(blk, interactionsByModule));
                    break;
            }
        }

        return new ArchboardSpec(
            env.Id,
            title,
            toolbarItems,
            filters,
            layoutSlots,
            cards,
            interactionsByModule);
    }

    private static ArchboardCardSpec ParseCard(
        BlockDeclarationSyntax blk,
        IReadOnlyDictionary<string, IReadOnlyList<ArchboardInteractionRule>> interactionsByModule)
    {
        var id = UnwrapOption(blk.Opener.Identifier) ?? "card";
        var title = ExtractAsTitle(blk.Tokens) ?? id;
        var diagramKind = "mermaid";
        string? palette = null;
        string? interactionId = null;
        var inlineInteractions = new List<ArchboardInteractionRule>();

        var view = UnitGrammar.view(blk.Members);
        foreach (var clause in view.Clauses)
        {
            if (clause.Kind is ClauseKind.UseClause uc &&
                string.Equals(uc.kind, "interaction", StringComparison.OrdinalIgnoreCase))
            {
                interactionId = uc.target;
            }
        }

        foreach (var sub in view.Blocks)
        {
            var skw = sub.Opener.Keyword.Trim().ToLowerInvariant();
            if (skw is "mermaid" or "table" or "number" or "gantt")
            {
                diagramKind = skw;
                var sView = UnitGrammar.view(sub.Members);
                foreach (var p in sView.Properties)
                {
                    if (string.Equals(p.Key, "palette", StringComparison.OrdinalIgnoreCase))
                    {
                        palette = PipeTable.unquote(p.ValueText).Trim();
                    }
                }
            }
            else if (skw == "click")
            {
                inlineInteractions.AddRange(ParseInteractionMembers(sub.Members));
            }
        }

        var resolvedInteractions = inlineInteractions.Count > 0
            ? inlineInteractions
            : (!string.IsNullOrWhiteSpace(interactionId) && interactionsByModule.TryGetValue(interactionId, out var bound)
                ? bound
                : Array.Empty<ArchboardInteractionRule>());

        return new ArchboardCardSpec(id, title, diagramKind, palette, interactionId, resolvedInteractions);
    }

    private static string? ExtractAsTitle(SyntaxToken[] tokens)
    {
        for (var i = 0; i < tokens.Length - 1; i++)
        {
            if (string.Equals(tokens[i].Text, "as", StringComparison.OrdinalIgnoreCase))
            {
                return PipeTable.unquote(tokens[i + 1].Text).Trim();
            }
        }
        return null;
    }

    private static IReadOnlyList<ArchboardLayoutSlot> ParseGridSlots(SurfaceAstNode[] members)
    {
        var slots = new List<ArchboardLayoutSlot>();
        var view = UnitGrammar.view(members);
        foreach (var node in view.CustomNodes)
        {
            if (node.Payload is not GridRowPayload row || row.IsRuler)
            {
                continue;
            }

            foreach (var cell in row.Cells)
            {
                if (!cell.IsEmpty)
                {
                    slots.Add(new ArchboardLayoutSlot(cell.Id, UnwrapIntOption(cell.Weight) ?? 1));
                }
            }
        }

        return slots;
    }

    private static int? UnwrapIntOption(FSharpOption<int>? opt) =>
        opt is not null && FSharpOption<int>.get_IsSome(opt) ? opt.Value : null;

    private static IReadOnlyList<ArchboardFilterSpec> ParseFilterMembers(SurfaceAstNode[] members)
    {
        var list = new List<ArchboardFilterSpec>();
        var decl = new Construct.Declaration<ArchboardFilterSpec>(
            "filters",
            ["id", "bind", "column", "label", "widget"],
            FuncConvert.FromFunc<Microsoft.FSharp.Collections.FSharpMap<string, string>, ArchboardFilterSpec>(m =>
            {
                var id = PipeTable.unquote(Construct.requireCell(m, "filters", "<filter>", "id")).Trim();
                var bind = UnwrapOption(Construct.tryCell(m, "bind")) is { } b ? PipeTable.unquote(b).Trim() : "field";
                var col = UnwrapOption(Construct.tryCell(m, "column")) is { } c ? PipeTable.unquote(c).Trim() : id;
                var label = UnwrapOption(Construct.tryCell(m, "label")) is { } l ? PipeTable.unquote(l).Trim() : id;
                var widget = UnwrapOption(Construct.tryCell(m, "widget")) is { } w ? PipeTable.unquote(w).Trim() : "combobox";
                return new ArchboardFilterSpec(id, bind, col, label, widget);
            }),
            FuncConvert.FromAction<ArchboardFilterSpec>(list.Add));

        Construct.projectAst(decl, FSharpOption<string>.Some("filter"), "id", members);
        return list;
    }

    private static IReadOnlyList<ArchboardInteractionRule> ParseInteractionMembers(SurfaceAstNode[] members)
    {
        var list = new List<ArchboardInteractionRule>();
        var decl = new Construct.Declaration<ArchboardInteractionRule>(
            "interaction",
            ["trigger", "target", "action"],
            FuncConvert.FromFunc<Microsoft.FSharp.Collections.FSharpMap<string, string>, ArchboardInteractionRule>(m =>
            {
                var trigger = PipeTable.unquote(Construct.requireCell(m, "interaction", "<interaction>", "trigger")).Trim();
                var target = UnwrapOption(Construct.tryCell(m, "target")) is { } t ? PipeTable.unquote(t).Trim() : "node";
                var action = PipeTable.unquote(Construct.requireCell(m, "interaction", "<interaction>", "action")).Trim();
                return new ArchboardInteractionRule(trigger, target, action);
            }),
            FuncConvert.FromAction<ArchboardInteractionRule>(list.Add));

        Construct.projectAst(decl, FSharpOption<string>.None, "trigger", members);
        return list;
    }

    private static string ReadEmbeddedResource(string logicalName)
    {
        var asm = typeof(ArchboardCompiler).Assembly;
        using var stream = asm.GetManifestResourceStream(logicalName)
            ?? throw new FileNotFoundException($"Embedded stdlib unit not found: '{logicalName}'.", logicalName);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static T? UnwrapOption<T>(FSharpOption<T>? opt) where T : class =>
        opt is not null && FSharpOption<T>.get_IsSome(opt) ? opt.Value : null;
}
