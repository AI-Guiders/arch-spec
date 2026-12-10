using AIGuiders.Platform.Modeling.Core.Identity;
using AIGuiders.Platform.Modeling.Language.Parse.Core;
using AIGuiders.Platform.Modeling.Language.Parse.Formatting;
using AIGuiders.Platform.Modeling.Language.Parse.Lexing;
using AIGuiders.Platform.Modeling.Language.Parse.Syntax;
using Microsoft.FSharp.Core;

namespace ArchSpec.Architecture;

public sealed record ReverseProjectItem(
    string Name,
    string RelativePath);

public sealed record ReverseProjectEdge(
    string FromProject,
    string ToProject);

public sealed record AspecGeneratedFile(
    string RelativePath,
    string Content);

public sealed record AspecProjectPlan(
    string ProjectName,
    string RootNamespace,
    IReadOnlyList<AspecGeneratedFile> Files);

public interface IAspecReversePlanner
{
    AspecProjectPlan BuildFromSolution(
        LanguageAlphabet alphabet,
        string projectName,
        string rootNamespace,
        IReadOnlyList<ReverseProjectItem> projects,
        IReadOnlyList<ReverseProjectEdge> edges);
}

public sealed class AspecReversePlanner : IAspecReversePlanner
{
    public AspecProjectPlan BuildFromSolution(
        LanguageAlphabet alphabet,
        string projectName,
        string rootNamespace,
        IReadOnlyList<ReverseProjectItem> projects,
        IReadOnlyList<ReverseProjectEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(alphabet);

        var srcProjects = projects.Where(p => IsUnderSourceTree(p.RelativePath)).ToArray();
        if (srcProjects.Length == 0)
            srcProjects = projects.ToArray();

        var commonPrefix = DetectCommonNamespacePrefix(srcProjects.Select(p => p.Name));
        var layerByProject = new Dictionary<string, (string Family, LayerId LayerId, string Pattern)>(StringComparer.OrdinalIgnoreCase);

        foreach (var proj in srcProjects)
        {
            var (family, layerId, pattern) = ClassifyProject(proj.Name, commonPrefix);
            layerByProject[proj.Name] = (family, layerId, pattern);
        }

        var families = layerByProject.Values
            .GroupBy(x => x.Family, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var layerEdges = CollectLayerEdges(edges, layerByProject);
        var unitExt = ResolveFirstExtension(alphabet.UnitFileExtensions, ".as");
        var projExt = ResolveFirstExtension(alphabet.ProjectFileExtensions, ".asproj");
        var (archKind, importKind) = ResolveConsumerUnitKinds(alphabet);
        var systemKind = ResolveRootUnitKind(alphabet);

        long counter = 0;
        var nextId = FuncConvert.FromFunc<Unit, Identity<SyntaxNode, NumericId>>(_ =>
            Identity<SyntaxNode, NumericId>.NewIdentity(NumericIdModule.ofCounter(++counter)));

        var safeProjId = SanitizeIdentifier(projectName);
        var files = new List<AspecGeneratedFile>
        {
            BuildProjectFile(alphabet, nextId, safeProjId, projExt, rootNamespace),
        };

        var allLayerIds = new List<LayerId>();
        var importedUnits = new List<string>();

        foreach (var famGroup in families)
        {
            var famNs = $"{rootNamespace}.Layers.{famGroup.Key}";
            importedUnits.Add(famNs);
            files.Add(BuildLayerFile(alphabet, nextId, safeProjId, unitExt, archKind, famNs, famGroup, allLayerIds));
        }

        var boundariesNs = $"{rootNamespace}.Boundaries";
        importedUnits.Add(boundariesNs);
        files.Add(BuildBoundariesFile(alphabet, nextId, safeProjId, unitExt, archKind, boundariesNs));
        files.Add(BuildTopologyFile(alphabet, nextId, safeProjId, unitExt, systemKind, importKind, rootNamespace, importedUnits, layerEdges, allLayerIds));

        return new AspecProjectPlan(safeProjId, rootNamespace, files);
    }

    private static AspecGeneratedFile BuildProjectFile(
        LanguageAlphabet alphabet,
        FSharpFunc<Unit, Identity<SyntaxNode, NumericId>> nextId,
        string safeProjId,
        string projExt,
        string rootNamespace)
    {
        var mod = AstPrinter.synthesizeModule(
            alphabet,
            nextId,
            "project",
            safeProjId,
            [
                AstPrinter.synthesizeNamespace(alphabet, nextId, rootNamespace),
                AstPrinter.synthesizeBlankLine(nextId),
                AstPrinter.synthesizeBracketListProperty(nextId, "source_roots", ["."], quoteItems: true),
            ]);
        return new AspecGeneratedFile($"{safeProjId}{projExt}", PrintUnit(nextId, mod));
    }

    private static AspecGeneratedFile BuildLayerFile(
        LanguageAlphabet alphabet,
        FSharpFunc<Unit, Identity<SyntaxNode, NumericId>> nextId,
        string safeProjId,
        string unitExt,
        string archKind,
        string famNs,
        IGrouping<string, (string Family, LayerId LayerId, string Pattern)> famGroup,
        List<LayerId> allLayerIds)
    {
        var famSlug = SanitizeIdentifier(famGroup.Key);
        var unitName = $"{safeProjId}.layers.{famSlug}";
        string[] headers = ["id", "pattern"];

        var layerMembers = new List<SurfaceAstNode>
        {
            AstPrinter.synthesizeBlock(
                alphabet,
                nextId,
                BlockOpener.NewAnonymous("with"),
                [AstPrinter.synthesizeIdentProperty(nextId, "kind", "assembly")],
                includeEnd: true),
            AstPrinter.synthesizeBlankLine(nextId),
            AstPrinter.synthesizeTableHeader(nextId, headers),
        };

        foreach (var layerGrp in famGroup.GroupBy(x => x.LayerId).OrderBy(g => g.Key.Value, StringComparer.OrdinalIgnoreCase))
        {
            allLayerIds.Add(layerGrp.Key);
            var patterns = string.Join(
                ", ",
                layerGrp.Select(x => x.Pattern)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase));
            layerMembers.Add(AstPrinter.synthesizeTableRow(nextId, headers, [layerGrp.Key.Value, patterns]));
        }

        var layersBlock = AstPrinter.synthesizeBlock(
            alphabet,
            nextId,
            BlockOpener.NewAnonymous("layers"),
            [.. layerMembers],
            includeEnd: true);

        var mod = AstPrinter.synthesizeModule(
            alphabet,
            nextId,
            archKind,
            unitName,
            [
                AstPrinter.synthesizeNamespace(alphabet, nextId, famNs),
                AstPrinter.synthesizeBlankLine(nextId),
                layersBlock,
                AstPrinter.synthesizeEndBlock(alphabet, nextId, archKind, FSharpOption<string>.None),
            ]);

        return new AspecGeneratedFile(
            $"layers/{famSlug}{unitExt}",
            PrintUnit(nextId, AstPrinter.synthesizeDocComment(nextId, $"Слой семейства {famGroup.Key} (сгенерировано reverse из решения)."), mod));
    }

    private static AspecGeneratedFile BuildBoundariesFile(
        LanguageAlphabet alphabet,
        FSharpFunc<Unit, Identity<SyntaxNode, NumericId>> nextId,
        string safeProjId,
        string unitExt,
        string archKind,
        string boundariesNs)
    {
        string[] headers = ["id", "kind", "pattern"];
        var block = AstPrinter.synthesizeBlock(
            alphabet,
            nextId,
            BlockOpener.NewAnonymous("layers"),
            [
                AstPrinter.synthesizeTableHeader(nextId, headers),
                AstPrinter.synthesizeTableRow(nextId, headers, ["ui_extern", "external", "Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.*"]),
                AstPrinter.synthesizeTableRow(nextId, headers, ["fs_io", "api", "System.IO.File, System.IO.Directory"]),
            ],
            includeEnd: true);

        var mod = AstPrinter.synthesizeModule(
            alphabet,
            nextId,
            archKind,
            $"{safeProjId}.boundaries",
            [
                AstPrinter.synthesizeNamespace(alphabet, nextId, boundariesNs),
                AstPrinter.synthesizeBlankLine(nextId),
                block,
                AstPrinter.synthesizeEndBlock(alphabet, nextId, archKind, FSharpOption<string>.None),
            ]);

        return new AspecGeneratedFile(
            $"boundaries{unitExt}",
            PrintUnit(nextId, AstPrinter.synthesizeDocComment(nextId, "Внешние границы и запрещённые системные API."), mod));
    }

    private static AspecGeneratedFile BuildTopologyFile(
        LanguageAlphabet alphabet,
        FSharpFunc<Unit, Identity<SyntaxNode, NumericId>> nextId,
        string safeProjId,
        string unitExt,
        string systemKind,
        string importKind,
        string rootNamespace,
        IReadOnlyList<string> importedUnits,
        HashSet<(LayerId From, LayerId To)> layerEdges,
        IReadOnlyList<LayerId> allLayerIds)
    {
        var members = new List<SurfaceAstNode>
        {
            AstPrinter.synthesizeNamespace(alphabet, nextId, rootNamespace),
        };
        foreach (var impNs in importedUnits)
            members.Add(AstPrinter.synthesizeImport(alphabet, nextId, FSharpOption<string>.Some(importKind), impNs, FSharpOption<string>.None));
        members.Add(AstPrinter.synthesizeBlankLine(nextId));

        if (layerEdges.Count > 0)
        {
            var flows = layerEdges
                .OrderBy(e => e.From.Value, StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => e.To.Value, StringComparer.OrdinalIgnoreCase)
                .Select(e => AstPrinter.synthesizeFlowLink(alphabet, nextId, e.From.Value, e.To.Value))
                .ToArray();
            members.Add(AstPrinter.synthesizeBlock(alphabet, nextId, BlockOpener.NewAnonymous("allow"), flows, includeEnd: true));
        }

        if (allLayerIds.Count > 0)
        {
            var cycleItems = allLayerIds.Select(l => l.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            members.Add(AstPrinter.synthesizeBlock(
                alphabet,
                nextId,
                BlockOpener.NewAnonymous("invariants"),
                [
                    AstPrinter.synthesizeIdentProperty(nextId, "default", "allow"),
                    AstPrinter.synthesizeBracketListProperty(nextId, "no_cycles", cycleItems, quoteItems: false),
                ],
                includeEnd: true));
        }

        members.Add(AstPrinter.synthesizeEndBlock(alphabet, nextId, systemKind, FSharpOption<string>.None));
        var mod = AstPrinter.synthesizeModule(alphabet, nextId, systemKind, $"{safeProjId}.topology", [.. members]);

        return new AspecGeneratedFile(
            $"topology{unitExt}",
            PrintUnit(nextId, AstPrinter.synthesizeDocComment(nextId, "Топология зависимостей (снята reverse из .slnx)."), mod));
    }

    private static string PrintUnit(
        FSharpFunc<Unit, Identity<SyntaxNode, NumericId>> nextId,
        params SurfaceAstNode[] members) =>
        AstPrinter.print(AstPrinter.synthesizeCompilationUnit(nextId, members), FormatOptionsModule.defaultOptions);

    private static HashSet<(LayerId From, LayerId To)> CollectLayerEdges(
        IReadOnlyList<ReverseProjectEdge> edges,
        Dictionary<string, (string Family, LayerId LayerId, string Pattern)> layerByProject)
    {
        var layerEdges = new HashSet<(LayerId From, LayerId To)>();
        foreach (var edge in edges)
        {
            if (layerByProject.TryGetValue(edge.FromProject, out var fromInfo)
                && layerByProject.TryGetValue(edge.ToProject, out var toInfo)
                && !fromInfo.LayerId.Equals(toInfo.LayerId))
            {
                layerEdges.Add((fromInfo.LayerId, toInfo.LayerId));
            }
        }
        return layerEdges;
    }

    private static string ResolveFirstExtension(Microsoft.FSharp.Collections.FSharpList<string> exts, string fallback)
    {
        var head = exts.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e));
        if (string.IsNullOrWhiteSpace(head))
            return fallback;
        var trimmed = head.Trim();
        return trimmed.StartsWith('.') ? trimmed : "." + trimmed;
    }

    private static (string ArchKind, string ImportKind) ResolveConsumerUnitKinds(LanguageAlphabet alphabet)
    {
        foreach (var entry in alphabet.Units.Entries)
        {
            if (entry.Role == UnitManifestRole.Consumer
                && entry.ImportKeyword is { } impOpt
                && FSharpOption<string>.get_IsSome(impOpt)
                && !string.IsNullOrWhiteSpace(impOpt.Value))
            {
                return (entry.UnitKeyword, impOpt.Value);
            }
        }

        foreach (var entry in alphabet.Units.Entries)
        {
            if (entry.ImportKeyword is { } impOpt
                && FSharpOption<string>.get_IsSome(impOpt)
                && !string.IsNullOrWhiteSpace(impOpt.Value))
            {
                return (entry.UnitKeyword, impOpt.Value);
            }
        }

        return ("architecture", "architectures");
    }

    private static string ResolveRootUnitKind(LanguageAlphabet alphabet) =>
        alphabet.Units.Entries.FirstOrDefault(e => e.Role == UnitManifestRole.Root)?.UnitKeyword ?? "system";

    private static bool IsUnderSourceTree(string relPath)
    {
        var norm = relPath.Replace('\\', '/').TrimStart('/');
        return norm.StartsWith("src/", StringComparison.OrdinalIgnoreCase)
            || norm.StartsWith("plugins/", StringComparison.OrdinalIgnoreCase)
            || norm.StartsWith("connectors/", StringComparison.OrdinalIgnoreCase)
            || norm.StartsWith("publishing/", StringComparison.OrdinalIgnoreCase);
    }

    private static string DetectCommonNamespacePrefix(IEnumerable<string> names)
    {
        var splitNames = names
            .Select(n => n.Split('.', StringSplitOptions.RemoveEmptyEntries))
            .Where(parts => parts.Length >= 3)
            .ToArray();
        if (splitNames.Length == 0)
            return "";

        var first = splitNames[0];
        var prefixLen = 0;
        for (var i = 0; i < first.Length - 1; i++)
        {
            var seg = first[i];
            if (splitNames.All(parts => parts.Length > i + 1 && string.Equals(parts[i], seg, StringComparison.OrdinalIgnoreCase)))
                prefixLen = i + 1;
            else
                break;
        }

        return prefixLen > 0 ? string.Join('.', first.Take(prefixLen)) + "." : "";
    }

    private static (string Family, LayerId LayerId, string Pattern) ClassifyProject(string projectName, string commonPrefix)
    {
        var hasPrefix = !string.IsNullOrEmpty(commonPrefix)
            && projectName.StartsWith(commonPrefix, StringComparison.OrdinalIgnoreCase);
        var trimmed = hasPrefix ? projectName[commonPrefix.Length..] : projectName;
        var activePrefix = hasPrefix ? commonPrefix : "";

        var parts = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var family = parts.Length > 0 ? parts[0] : trimmed;

        if (parts.Length >= 2)
        {
            var sub = parts[1];
            var layerName = SanitizeIdentifier($"{family}_{sub}");
            var baseName = $"{activePrefix}{family}.{sub}";
            var pattern = parts.Length == 2 ? baseName : $"{baseName}.*";
            return (family, new LayerId(layerName), pattern);
        }

        return (family, new LayerId(SanitizeIdentifier(family)), $"{activePrefix}{family}");
    }

    private static string SanitizeIdentifier(string raw)
    {
        var chars = raw.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray();
        return new string(chars).ToLowerInvariant();
    }
}
