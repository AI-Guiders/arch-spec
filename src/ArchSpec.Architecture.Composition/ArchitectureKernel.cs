namespace ArchSpec.Architecture;

public sealed class ArchitectureKernel : IArchitectureKernel
{
    private readonly IReadOnlyList<IArchitectureEngine> _orderedEngines;
    private readonly Dictionary<string, IArchitectureEngine> _enginesByName;

    public ArchitectureKernel(IEnumerable<IArchitectureEngine> engines)
    {
        ArgumentNullException.ThrowIfNull(engines);

        _enginesByName = new Dictionary<string, IArchitectureEngine>(StringComparer.OrdinalIgnoreCase);

        var list = new List<IArchitectureEngine>();
        foreach (var eng in engines)
        {
            if (!_enginesByName.ContainsKey(eng.Name))
                list.Add(eng);
            _enginesByName[eng.Name] = eng;
        }
        _orderedEngines = list;
    }

    public IReadOnlyList<IArchitectureEngine> ResolveEngines(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
            return _orderedEngines.Count > 0 ? [_orderedEngines[0]] : throw new InvalidOperationException("No architecture engines registered.");

        var list = new List<IArchitectureEngine>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in names)
        {
            var norm = raw.Trim().ToLowerInvariant();
            if (norm == "all")
            {
                foreach (var eng in _orderedEngines)
                {
                    if (seen.Add(eng.Name))
                        list.Add(eng);
                }
            }
            else
            {
                if (!_enginesByName.TryGetValue(norm, out var eng))
                    throw new ArgumentException($"Unknown engine '{norm}'. Registered: {string.Join(" | ", _enginesByName.Keys)}.");
                if (seen.Add(eng.Name))
                    list.Add(eng);
            }
        }

        return list;
    }

    public static ArchitectureEngineOptions BuildEngineOptions(ArchitectureKernelRequest request, ArchitectureSpec? spec = null) =>
        new(
            request.AssemblyPaths ?? [],
            request.Configuration,
            RepoRoot: request.RepoRoot,
            SolutionPath: request.SolutionPath,
            MaxWitnessesPerProject: request.AllAnchors || request.FocusEdge is not null ? int.MaxValue : 2,
            MaxWitnessesPerEdge: request.AllAnchors || request.FocusEdge is not null ? int.MaxValue : 25,
            Guards: spec?.Guards);

    public IReadOnlyList<EngineReport> Verify(ArchitectureSpec spec, ArchitectureKernelRequest request)
    {
        var policy = new ArchitecturePolicy(spec);
        var engines = ResolveEngines(request.Engines);
        var options = BuildEngineOptions(request, spec);

        var reports = new List<EngineReport>(engines.Count);
        foreach (var engine in engines)
        {
            var observed = engine.Observe(spec.Layers, options);
            reports.Add(policy.Evaluate(observed, request.FocusEdge));
        }
        return reports;
    }

    public ArchitectureScene BuildDeclaredScene(ArchitectureSpec spec, IReadOnlyList<EngineReport>? reports = null, ColorByAxis? colorByOverride = null) =>
        new ArchitecturePolicy(spec).BuildDeclaredScene(reports, colorByOverride);

    public ArchitectureScene BuildActualScene(ArchitectureSpec spec, ArchitectureKernelRequest request)
    {
        var policy = new ArchitecturePolicy(spec);
        var engines = ResolveEngines(request.Engines);
        var primary = engines[0];
        var options = BuildEngineOptions(request);
        var observed = primary.Observe(spec.Layers, options);

        return policy.BuildActualScene(observed, includeAllowed: request.IncludeAllowed, colorByOverride: request.ColorByOverride);
    }

    public ArchitectureScene SliceSceneForLayer(ArchitectureScene scene, LayerId focusLayer) =>
        ArchitecturePolicy.SliceSceneForLayer(scene, focusLayer);

    public IReadOnlyList<LayerSceneSlice> BuildLayerSlices(ArchitectureScene scene) =>
        ArchitecturePolicy.BuildLayerSlices(scene);
}
