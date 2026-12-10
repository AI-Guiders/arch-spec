using AIGuiders.Platform.Modeling.LanguageIntelligence.Relations;
using AIGuiders.Platform.Modeling.Notations.Bracket;
using Microsoft.FSharp.Core;

namespace ArchSpec.Architecture;

public enum ActualEdgeStatus
{
    Allowed,
    Denied,
    Undeclared,
}

public readonly record struct SceneGroup : IEquatable<SceneGroup>
{
    public static readonly SceneGroup Platform = new("Platform");
    public static readonly SceneGroup Boundaries = new("Boundaries");

    public string Value { get; }

    public SceneGroup(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public bool Equals(SceneGroup other) =>
        StringComparer.OrdinalIgnoreCase.Equals(Value, other.Value);

    public override int GetHashCode() =>
        StringComparer.OrdinalIgnoreCase.GetHashCode(Value ?? "");

    public override string ToString() => Value ?? "";
}

public sealed record ViolationWitness(
    string ProjectName,
    string TargetSymbol,
    RelationSpec? CodeEditAnchor = null,
    string? FallbackLocation = null)
{
    public string FormatAnchor()
    {
        if (CodeEditAnchor is RelationSpec.CodeEdit { target: CodeTarget.Symbol sym }
            && sym.doc is DocumentRef.File file)
        {
            var textHint = CodeEditWireEncoding.tryDecodeText(sym.symbol.Container);
            var textVal = textHint is not null && FSharpOption<string>.get_IsSome(textHint) ? textHint.Value : null;
            var member = sym.symbol.Name;
            var hasMember = !string.IsNullOrWhiteSpace(member);
            var hasText = !string.IsNullOrWhiteSpace(textVal);

            if (hasMember && hasText)
                return $"[Kind:CodeEdit; File:{file.Item.Value}; Member:{member}; Text:{textVal}]";
            if (hasMember)
                return $"[Kind:CodeEdit; File:{file.Item.Value}; Member:{member}]";
            if (hasText)
                return $"[Kind:CodeEdit; File:{file.Item.Value}; Text:{textVal}]";
            return $"[Kind:CodeEdit; File:{file.Item.Value}]";
        }

        return FallbackLocation ?? ProjectName;
    }

    public string Format() => $"{FormatAnchor()} -> {TargetSymbol}";
}

public sealed record ArchitectureEngineOptions(
    IReadOnlyList<string> AssemblyPaths,
    string? Configuration = null,
    string? RepoRoot = null,
    IReadOnlyList<string>? ProjectPaths = null,
    string? SolutionPath = null,
    int MaxWitnessesPerProject = 2,
    int MaxWitnessesPerEdge = 25);

public sealed record ArchCheckResult(
    string RuleId,
    LayerId? From,
    LayerId? To,
    bool Passed,
    bool Skipped,
    string Summary,
    string? DocComment,
    IReadOnlyList<ViolationWitness> Violations);

public sealed record EngineReport(
    string EngineName,
    int LoadedAssemblyCount,
    int LoadedTypeCount,
    IReadOnlyList<ArchCheckResult> Results)
{
    public bool Passed => Results.All(r => r.Passed || r.Skipped);
    public int FailedCount => Results.Count(r => !r.Passed && !r.Skipped);
}

public interface IArchitectureEngine
{
    string Name { get; }
    bool RequiresCompiledAssemblies => false;
    ObservedArchitecture Observe(IReadOnlyList<LayerDef> layers, ArchitectureEngineOptions options);
}

public interface IAssemblyDiscovery
{
    IReadOnlyList<string> DiscoverFromDirectory(string dir);
    IReadOnlyList<string> DiscoverFromRepoRoot(string repoRoot, string? preferredConfig = null);
    IReadOnlyDictionary<string, string> IndexAssembliesInDirectories(IReadOnlyList<string> directories);
}

public sealed record ScaffoldExecutionSummary(
    string SolutionPath,
    int ProjectsCreated,
    int ReferencesAdded);

public interface IScaffoldExecutor
{
    ScaffoldExecutionSummary Execute(ScaffoldPlan plan, string outputRoot, bool overwrite = false);
}

public sealed record SolutionTopologySnapshot(
    IReadOnlyList<ReverseProjectItem> Projects,
    IReadOnlyList<ReverseProjectEdge> Edges);

public interface ISolutionTopologySource
{
    SolutionTopologySnapshot Load(string slnxPath);
}

public sealed record SceneNode(
    LayerId Id,
    LayerKind Kind,
    SceneGroup Group,
    string? Description = null,
    string? Role = null,
    NodeStyle? Style = null);

public sealed record SceneEdge(
    LayerId From,
    LayerId To,
    ActualEdgeStatus Status,
    IReadOnlyList<string> Projects)
{
    public int ProjectCount => Projects.Count;
}

public sealed record ArchitectureScene(
    string Title,
    bool IsActual,
    bool DarkCockpit,
    IReadOnlyList<SceneNode> Nodes,
    IReadOnlyList<SceneEdge> Edges)
{
    public bool IsAllClear => DarkCockpit && IsActual && Edges.Count == 0;
}

public sealed record ArchitectureKernelRequest(
    IReadOnlyList<string> Engines,
    IReadOnlyList<string>? AssemblyPaths = null,
    string? RepoRoot = null,
    string? SolutionPath = null,
    string? Configuration = null,
    (LayerId From, LayerId To)? FocusEdge = null,
    bool AllAnchors = false,
    bool IncludeAllowed = false,
    ColorByAxis? ColorByOverride = null);

public sealed record LayerSceneSlice(
    LayerId LayerId,
    ArchitectureScene Scene);

public interface IArchitectureKernel
{
    IReadOnlyList<IArchitectureEngine> ResolveEngines(IReadOnlyList<string> names);
    IReadOnlyList<EngineReport> Verify(ArchitectureSpec spec, ArchitectureKernelRequest request);
    ArchitectureScene BuildDeclaredScene(ArchitectureSpec spec, IReadOnlyList<EngineReport>? reports = null, ColorByAxis? colorByOverride = null);
    ArchitectureScene BuildActualScene(ArchitectureSpec spec, ArchitectureKernelRequest request);
    ArchitectureScene SliceSceneForLayer(ArchitectureScene scene, LayerId focusLayer);
    IReadOnlyList<LayerSceneSlice> BuildLayerSlices(ArchitectureScene scene);
}
