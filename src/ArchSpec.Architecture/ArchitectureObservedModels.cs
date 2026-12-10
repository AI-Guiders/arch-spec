namespace ArchSpec.Architecture;

public sealed record ObservedLayerStats(
    int ProjectCount,
    int TypeCount);

public sealed record ObservedLayerEdge(
    LayerId From,
    LayerId To,
    IReadOnlyList<string> Projects,
    IReadOnlyList<ViolationWitness> Witnesses)
{
    public int ProjectCount => Projects.Count;
}

public sealed record ObservedDependencyGraph(
    IReadOnlyDictionary<string, HashSet<string>> EdgesByProject,
    IReadOnlyDictionary<string, IReadOnlySet<LayerId>> LayersByProject);

public sealed record ObservedArchitecture(
    string EngineName,
    int LoadedAssemblyCount,
    int LoadedTypeCount,
    IReadOnlyDictionary<LayerId, ObservedLayerStats> LayerStats,
    IReadOnlyList<ObservedLayerEdge> Edges,
    ObservedDependencyGraph ProjectGraph,
    IReadOnlyList<ViolationWitness> Warnings);
