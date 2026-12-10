using System.Numerics;
using System.Reflection;
using System.Runtime.Loader;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

namespace ArchSpec.Architecture.Engines.ArchUnitNet;

public sealed class ArchUnitNetEngine(IAssemblyDiscovery discovery) : IArchitectureEngine
{
    private readonly IAssemblyDiscovery _discovery =
        discovery ?? throw new ArgumentNullException(nameof(discovery));
    public string Name => "archunitnet";
    public bool RequiresCompiledAssemblies => true;

    public ObservedArchitecture Observe(IReadOnlyList<LayerDef> layers, ArchitectureEngineOptions options)
    {
        if (options.AssemblyPaths.Count == 0)
        {
            return new ObservedArchitecture(
                Name,
                0,
                0,
                new Dictionary<LayerId, ObservedLayerStats>(),
                [],
                new ObservedDependencyGraph(
                    new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase),
                    new Dictionary<string, IReadOnlySet<LayerId>>(StringComparer.OrdinalIgnoreCase)),
                [new ViolationWitness("discover", "No assemblies found to analyze.", FallbackLocation: "discover")]);
        }

        if (layers.Count > 64)
            throw new NotSupportedException($"ArchUnitNetEngine supports up to 64 layers (got {layers.Count}).");

        var architecture = LoadArchitecture(_discovery, options.AssemblyPaths, out var loadErrors, out var loadedCount);
        var warnings = loadErrors
            .Select(e => new ViolationWitness("load", e, FallbackLocation: e))
            .ToArray();

        ulong internalMask = 0;
        ulong assemblyLayerMask = 0;
        for (var i = 0; i < layers.Count; i++)
        {
            var bit = 1UL << i;
            if (layers[i].Kind is LayerKind.Assembly or LayerKind.Namespace)
                internalMask |= bit;
            if (layers[i].Kind == LayerKind.Assembly)
                assemblyLayerMask |= bit;
        }

        var matchCache = new Dictionary<(string Asm, string Ns, string Full), ulong>(TypeKeyComparer.OrdinalIgnoreCase);

        ulong MatchMaskCached(IType type)
        {
            var asm = ShortAssemblyName(type.Assembly?.Name);
            var ns = type.Namespace?.FullName ?? "";
            var full = type.FullName ?? "";
            var key = (asm, ns, full);
            if (matchCache.TryGetValue(key, out var cached))
                return cached;

            ulong mask = 0;
            for (var i = 0; i < layers.Count; i++)
            {
                if (MatchesLayerParts(asm, ns, full, layers[i]))
                    mask |= 1UL << i;
            }

            matchCache[key] = mask;
            return mask;
        }

        var typeCountsByLayer = new int[layers.Count];
        var asmFromMasks = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        var asmDiffTargets = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        var asmSameTargets = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        var asmDepGraph = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        var edgeWitnesses = new List<ViolationWitness>?[layers.Count, layers.Count];
        var edgeWitnessSeen = new HashSet<(string SourceType, string TargetType)>?[layers.Count, layers.Count];
        var asmWitnessCounts = new Dictionary<(string Asm, int From, int To), int>();

        foreach (var type in architecture.Types)
        {
            var fromMask = MatchMaskCached(type) & internalMask;
            if (fromMask == 0)
                continue;

            var fromAsm = ShortAssemblyName(type.Assembly?.Name);
            foreach (var fi in EnumerateBits(fromMask))
                typeCountsByLayer[fi]++;

            if (!string.IsNullOrEmpty(fromAsm))
            {
                asmFromMasks.TryGetValue(fromAsm, out var prevFrom);
                asmFromMasks[fromAsm] = prevFrom | fromMask;
                if (!asmDepGraph.TryGetValue(fromAsm, out var adj))
                {
                    adj = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    asmDepGraph[fromAsm] = adj;
                }
            }

            ulong typeDiffAsmMask = 0;
            ulong typeSameAsmMask = 0;

            foreach (var dep in type.Dependencies)
            {
                if (dep.Target is GenericParameter || dep.Target is null)
                    continue;

                var toAsm = ShortAssemblyName(dep.Target.Assembly?.Name);
                if (!string.IsNullOrEmpty(fromAsm)
                    && !string.IsNullOrEmpty(toAsm)
                    && !string.Equals(fromAsm, toAsm, StringComparison.OrdinalIgnoreCase))
                {
                    asmDepGraph[fromAsm].Add(toAsm);
                }

                var toMask = MatchMaskCached(dep.Target);
                if (toMask == 0)
                    continue;

                var isSameAsm = string.Equals(fromAsm, toAsm, StringComparison.OrdinalIgnoreCase);
                if (isSameAsm)
                    typeSameAsmMask |= toMask & ~assemblyLayerMask;
                else
                    typeDiffAsmMask |= toMask;

                RecordWitness(
                    layers,
                    fromMask,
                    toMask,
                    isSameAsm,
                    assemblyLayerMask,
                    fromAsm,
                    type.FullName ?? "",
                    new ViolationWitness(fromAsm, dep.Target.FullName ?? dep.Target.Name, FallbackLocation: type.FullName),
                    options.MaxWitnessesPerProject,
                    options.MaxWitnessesPerEdge,
                    edgeWitnesses,
                    edgeWitnessSeen,
                    asmWitnessCounts);
            }

            if (!string.IsNullOrEmpty(fromAsm))
            {
                if (typeDiffAsmMask != 0)
                {
                    asmDiffTargets.TryGetValue(fromAsm, out var prev);
                    asmDiffTargets[fromAsm] = prev | typeDiffAsmMask;
                }
                if (typeSameAsmMask != 0)
                {
                    asmSameTargets.TryGetValue(fromAsm, out var prev);
                    asmSameTargets[fromAsm] = prev | typeSameAsmMask;
                }
            }
        }

        // Fold per-assembly masks into ObservedArchitecture.
        var layerStats = new Dictionary<LayerId, ObservedLayerStats>();
        var layerAsmCounts = new int[layers.Count];
        var layersByProject = new Dictionary<string, IReadOnlySet<LayerId>>(StringComparer.OrdinalIgnoreCase);
        var edgeAssemblies = new HashSet<string>?[layers.Count, layers.Count];

        foreach (var (asm, fromMask) in asmFromMasks)
        {
            var layerSet = new HashSet<LayerId>();
            asmDiffTargets.TryGetValue(asm, out var diffMask);
            asmSameTargets.TryGetValue(asm, out var sameMask);

            foreach (var fi in EnumerateBits(fromMask))
            {
                layerAsmCounts[fi]++;
                layerSet.Add(layers[fi].Id);

                var combinedTo = (diffMask | sameMask) & ~(1UL << fi);
                foreach (var ti in EnumerateBits(combinedTo))
                {
                    if ((assemblyLayerMask & (1UL << fi)) != 0
                        && (assemblyLayerMask & (1UL << ti)) != 0
                        && (diffMask & (1UL << ti)) == 0)
                    {
                        continue;
                    }

                    (edgeAssemblies[fi, ti] ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)).Add(asm);
                }
            }

            layersByProject[asm] = layerSet;
        }

        for (var i = 0; i < layers.Count; i++)
        {
            if (layerAsmCounts[i] > 0 || typeCountsByLayer[i] > 0)
                layerStats[layers[i].Id] = new ObservedLayerStats(layerAsmCounts[i], typeCountsByLayer[i]);
        }

        var observedEdges = new List<ObservedLayerEdge>();
        for (var i = 0; i < layers.Count; i++)
        {
            for (var j = 0; j < layers.Count; j++)
            {
                if (i == j)
                    continue;

                var asms = edgeAssemblies[i, j];
                if (asms is null || asms.Count == 0)
                    continue;

                var projects = asms.OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToArray();
                var witnesses = edgeWitnesses[i, j]?.ToArray() ?? [];
                observedEdges.Add(new ObservedLayerEdge(layers[i].Id, layers[j].Id, projects, witnesses));
            }
        }

        return new ObservedArchitecture(
            Name,
            loadedCount,
            architecture.Types.Count(),
            layerStats,
            observedEdges,
            new ObservedDependencyGraph(asmDepGraph, layersByProject),
            warnings);
    }

    private static void RecordWitness(
        IReadOnlyList<LayerDef> layers,
        ulong fromMask,
        ulong toMask,
        bool isSameAsm,
        ulong assemblyLayerMask,
        string fromAsm,
        string sourceTypeFullName,
        ViolationWitness witness,
        int maxPerAsm,
        int maxPerEdge,
        List<ViolationWitness>?[,] edgeWitnesses,
        HashSet<(string, string)>?[,] edgeWitnessSeen,
        Dictionary<(string Asm, int From, int To), int> asmWitnessCounts)
    {
        foreach (var fi in EnumerateBits(fromMask))
        {
            var effectiveTo = toMask & ~(1UL << fi);
            if (isSameAsm && (assemblyLayerMask & (1UL << fi)) != 0)
                effectiveTo &= ~assemblyLayerMask;

            foreach (var ti in EnumerateBits(effectiveTo))
            {
                var list = edgeWitnesses[fi, ti];
                if (list is not null && list.Count >= maxPerEdge)
                    continue;

                var qKey = (fromAsm, fi, ti);
                asmWitnessCounts.TryGetValue(qKey, out var used);
                if (used >= maxPerAsm)
                    continue;

                list ??= edgeWitnesses[fi, ti] = [];
                var seen = edgeWitnessSeen[fi, ti] ??= new HashSet<(string, string)>();
                if (seen.Add((sourceTypeFullName, witness.TargetSymbol)))
                {
                    list.Add(witness);
                    asmWitnessCounts[qKey] = used + 1;
                }
            }
        }
    }

    private static ArchUnitNET.Domain.Architecture LoadArchitecture(
        IAssemblyDiscovery discovery,
        IReadOnlyList<string> assemblyPaths,
        out List<string> loadErrors,
        out int loadedCount)
    {
        var searchDirs = assemblyPaths
            .Select(Path.GetDirectoryName)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .ToArray();

        var alc = new ProbeLoadContext(discovery.IndexAssembliesInDirectories(searchDirs));
        var loaded = new List<System.Reflection.Assembly>(assemblyPaths.Count);
        loadErrors = [];

        foreach (var path in assemblyPaths)
        {
            try
            {
                loaded.Add(alc.LoadFromAssemblyPath(Path.GetFullPath(path)));
            }
            catch (Exception ex)
            {
                loadErrors.Add($"{Path.GetFileName(path)}: {ex.Message}");
            }
        }

        loadedCount = loaded.Count;
        return new ArchLoader().LoadAssemblies(loaded.ToArray()).Build();
    }

    private static bool MatchesLayerParts(string asmName, string nsName, string fullName, LayerDef layer)
    {
        foreach (var pat in layer.Patterns)
        {
            switch (layer.Kind)
            {
                case LayerKind.Assembly:
                    if (!string.IsNullOrEmpty(asmName) && LayerMatcher.MatchesGlob(pat, asmName))
                        return true;
                    break;
                case LayerKind.Namespace:
                case LayerKind.External:
                    if (!string.IsNullOrEmpty(nsName) && LayerMatcher.MatchesNamespaceOrGlob(pat, nsName))
                        return true;
                    if (!string.IsNullOrEmpty(asmName) && LayerMatcher.MatchesGlob(pat, asmName))
                        return true;
                    break;
                case LayerKind.Api:
                    if (!string.IsNullOrEmpty(fullName) && LayerMatcher.MatchesNamespaceOrGlob(pat, fullName))
                        return true;
                    break;
            }
        }

        return false;
    }

    private static IEnumerable<int> EnumerateBits(ulong mask)
    {
        while (mask != 0)
        {
            var bitIndex = BitOperations.TrailingZeroCount(mask);
            yield return bitIndex;
            mask &= mask - 1;
        }
    }

    private static string ShortAssemblyName(string? assemblyFullName)
    {
        if (string.IsNullOrWhiteSpace(assemblyFullName))
            return "";
        var comma = assemblyFullName.IndexOf(',', StringComparison.Ordinal);
        return comma >= 0 ? assemblyFullName[..comma].Trim() : assemblyFullName.Trim();
    }

    private sealed class TypeKeyComparer : IEqualityComparer<(string Asm, string Ns, string Full)>
    {
        public static readonly TypeKeyComparer OrdinalIgnoreCase = new();

        public bool Equals((string Asm, string Ns, string Full) x, (string Asm, string Ns, string Full) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Asm, y.Asm)
            && StringComparer.OrdinalIgnoreCase.Equals(x.Ns, y.Ns)
            && StringComparer.OrdinalIgnoreCase.Equals(x.Full, y.Full);

        public int GetHashCode((string Asm, string Ns, string Full) obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Asm),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Ns),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Full));
    }

    private sealed class ProbeLoadContext(IReadOnlyDictionary<string, string> byName) : AssemblyLoadContext(isCollectible: true)
    {
        protected override System.Reflection.Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name is not null && byName.TryGetValue(assemblyName.Name, out var path))
                return LoadFromAssemblyPath(path);
            return null;
        }
    }
}
