using ArchSpec.Abstractions.Navigation;
using ArchSpec.Architecture;
using ArchSpec.Architecture.Render;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ArchSpec.Plugin.Portal.Architecture.Services;

public sealed record PortalSpecOption(string Label, string FullPath);

public sealed record PortalLayerRow(
    string LayerId,
    string Kind,
    string GroupName,
    string RoleName,
    string Description,
    int PatternCount,
    int ProjectCount,
    int TypeCount);

public sealed record PortalEdgeRow(
    string FromLayer,
    string ToLayer,
    string Status,
    int ProjectCount,
    string Projects,
    string RuleDoc);

public sealed record PortalViolationRow(
    string RuleId,
    string Engine,
    string FromLayer,
    string ToLayer,
    string ProjectName,
    string Anchor,
    string TargetSymbol,
    string? AbsoluteFilePath = null,
    int? Line = null,
    string? DisplayLocation = null);

public sealed record ArchitecturePortalSnapshot(
    string SpecName,
    string SpecPath,
    string? SolutionPath,
    bool HasErrors,
    IReadOnlyList<string> Errors,
    string MermaidText,
    SceneLegend Legend,
    string ColorBy,
    string Engine,
    string StatusFilter,
    IReadOnlyList<string> FocusedLayerIds,
    int LayersCount,
    int AllowedCount,
    int DeniedCount,
    int ViolationsCount,
    IReadOnlyList<string> AvailableEngines,
    IReadOnlyList<PortalLayerRow> Layers,
    IReadOnlyList<PortalEdgeRow> Edges,
    IReadOnlyList<PortalViolationRow> Violations);

public sealed class ArchitecturePortalService(
    IArchitectureSpecCompiler compiler,
    IArchitectureKernel kernel,
    IAssemblyDiscovery discovery,
    IArchitectureRenderPipeline renderPipeline,
    IConfiguration configuration,
    IHostEnvironment environment,
    IEnumerable<ICodeLocationResolver>? codeLocationResolvers = null)
{
    private readonly Lock _cacheLock = new();
    private readonly Dictionary<string, CachedSpecState> _cache = new(StringComparer.OrdinalIgnoreCase);
    private ArchboardSpec? _portalBoard;

    public ArchboardSpec GetPortalBoard()
    {
        if (_portalBoard is { } board)
        {
            return board;
        }

        lock (_cacheLock)
        {
            return _portalBoard ??= ArchboardCompiler.LoadEmbeddedPortal(compiler);
        }
    }

    private sealed class CachedSpecState
    {
        public required ArchitectureSpec Spec { get; init; }
        public string? SolutionPath { get; set; }
        public Dictionary<string, ObservedArchitecture> ObservedByEngine { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, EngineReport> ReportsByEngine { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public string? GetConfiguredSpecPath()
    {
        var raw = Environment.GetEnvironmentVariable("ARCHSPEC_SPEC");
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = configuration["ArchSpec:SpecPath"];
        }

        return ResolveFromContentRoot(raw);
    }

    public string? GetConfiguredSolutionPath()
    {
        var raw = Environment.GetEnvironmentVariable("ARCHSPEC_SLNX");
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = configuration["ArchSpec:SolutionPath"];
        }

        return ResolveFromContentRoot(raw);
    }

    public IReadOnlyList<PortalSpecOption> GetConfiguredSpecs()
    {
        var list = new List<PortalSpecOption>();
        var primary = GetConfiguredSpecPath();
        if (!string.IsNullOrWhiteSpace(primary))
        {
            list.Add(new PortalSpecOption(Path.GetFileName(primary), primary));
        }

        foreach (var item in configuration.GetSection("ArchSpec:Specs").GetChildren())
        {
            var resolved = ResolveFromContentRoot(item.Value);
            if (!string.IsNullOrWhiteSpace(resolved)
                && !list.Any(x => string.Equals(x.FullPath, resolved, StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(new PortalSpecOption(Path.GetFileName(resolved), resolved));
            }
        }

        return list;
    }

    public ArchitecturePortalSnapshot BuildSnapshot(
        string specPath,
        string? colorBy = null,
        string? engine = null,
        string? statusFilter = null,
        IReadOnlyCollection<string>? focusLayerIds = null,
        bool forceRecompile = false)
    {
        var resolved = ResolveFromContentRoot(specPath) ?? specPath;
        var state = EnsureCompiled(resolved, forceRecompile);
        return ProjectSnapshot(state, resolved, colorBy, engine, statusFilter, focusLayerIds);
    }

    public ArchitecturePortalSnapshot VerifyWithEngines(
        string specPath,
        string? solutionOrRepoPath,
        string? colorBy = null,
        string? engine = null,
        string? statusFilter = null,
        IReadOnlyCollection<string>? focusLayerIds = null)
    {
        var resolvedSpec = ResolveFromContentRoot(specPath) ?? specPath;
        var state = EnsureCompiled(resolvedSpec, forceRecompile: true);
        if (!state.Spec.HasErrors && !string.IsNullOrWhiteSpace(solutionOrRepoPath))
        {
            var resolvedTarget = ResolveFromContentRoot(solutionOrRepoPath) ?? Path.GetFullPath(solutionOrRepoPath.Trim());
            var isSolutionFile = resolvedTarget.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
                || resolvedTarget.EndsWith(".sln", StringComparison.OrdinalIgnoreCase);
            var solutionPath = isSolutionFile ? resolvedTarget : null;
            var repoRoot = isSolutionFile ? Path.GetDirectoryName(resolvedTarget) : resolvedTarget;

            IReadOnlyList<string> assemblies = !string.IsNullOrWhiteSpace(repoRoot)
                ? discovery.DiscoverFromRepoRoot(repoRoot, preferredConfig: null)
                : [];

            var engOpts = new ArchitectureEngineOptions(
                assemblies,
                Configuration: null,
                RepoRoot: repoRoot,
                SolutionPath: solutionPath,
                MaxWitnessesPerProject: 4,
                MaxWitnessesPerEdge: 25,
                Guards: state.Spec.Guards);

            var policy = new ArchitecturePolicy(state.Spec);
            var observedByEngine = new Dictionary<string, ObservedArchitecture>(StringComparer.OrdinalIgnoreCase);
            var reportsByEngine = new Dictionary<string, EngineReport>(StringComparer.OrdinalIgnoreCase);

            foreach (var eng in kernel.ResolveEngines(["all"]))
            {
                if (eng.RequiresCompiledAssemblies && assemblies.Count == 0)
                {
                    continue;
                }

                try
                {
                    var obs = eng.Observe(state.Spec.Layers, engOpts);
                    observedByEngine[eng.Name] = obs;
                    reportsByEngine[eng.Name] = policy.Evaluate(obs);
                }
                catch
                {
                    // Skip engine if target workspace cannot be loaded by it
                }
            }

            lock (_cacheLock)
            {
                state.SolutionPath = resolvedTarget;
                state.ObservedByEngine.Clear();
                foreach (var (k, v) in observedByEngine) state.ObservedByEngine[k] = v;
                state.ReportsByEngine.Clear();
                foreach (var (k, v) in reportsByEngine) state.ReportsByEngine[k] = v;
            }
        }

        return ProjectSnapshot(state, resolvedSpec, colorBy, engine, statusFilter, focusLayerIds);
    }

    private string? ResolveFromContentRoot(string? rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            return null;
        }

        var trimmed = rawPath.Trim();
        return Path.IsPathRooted(trimmed)
            ? Path.GetFullPath(trimmed)
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, trimmed));
    }

    private CachedSpecState EnsureCompiled(string fullSpecPath, bool forceRecompile)
    {
        if (!forceRecompile)
        {
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(fullSpecPath, out var existing))
                {
                    return existing;
                }
            }
        }

        var compiled = compiler.Compile(fullSpecPath);
        var fresh = new CachedSpecState { Spec = compiled };

        lock (_cacheLock)
        {
            _cache[fullSpecPath] = fresh;
        }

        return fresh;
    }

    private ArchitecturePortalSnapshot ProjectSnapshot(
        CachedSpecState state,
        string specPath,
        string? colorByRaw,
        string? engineRaw,
        string? statusRaw,
        IReadOnlyCollection<string>? focusLayerIds)
    {
        var spec = state.Spec;
        var errors = spec.ErrorMessages.ToList();

        ColorByAxis? colorOverride = Enum.TryParse<ColorByAxis>(colorByRaw, ignoreCase: true, out var parsedAxis)
            ? parsedAxis
            : null;
        var activeColor = (colorOverride ?? spec.Colors?.By ?? ColorByAxis.Role).ToString().ToLowerInvariant();

        Dictionary<string, ObservedArchitecture> observedCopy;
        Dictionary<string, EngineReport> reportsCopy;
        string? solutionPath;
        lock (_cacheLock)
        {
            observedCopy = new Dictionary<string, ObservedArchitecture>(state.ObservedByEngine, StringComparer.OrdinalIgnoreCase);
            reportsCopy = new Dictionary<string, EngineReport>(state.ReportsByEngine, StringComparer.OrdinalIgnoreCase);
            solutionPath = state.SolutionPath;
        }

        var availableEngines = new List<string> { "declared" };
        availableEngines.AddRange(observedCopy.Keys);

        var activeEngine = !string.IsNullOrWhiteSpace(engineRaw) && availableEngines.Contains(engineRaw, StringComparer.OrdinalIgnoreCase)
            ? availableEngines.First(x => string.Equals(x, engineRaw, StringComparison.OrdinalIgnoreCase))
            : "declared";

        var activeStatus = string.IsNullOrWhiteSpace(statusRaw) ? "all" : statusRaw.Trim();
        var includeAllowed = string.Equals(activeStatus, "Allowed", StringComparison.OrdinalIgnoreCase);

        var policy = new ArchitecturePolicy(spec);
        ArchitectureScene scene;
        if (!string.Equals(activeEngine, "declared", StringComparison.OrdinalIgnoreCase)
            && observedCopy.TryGetValue(activeEngine, out var selectedObserved))
        {
            scene = policy.BuildActualScene(selectedObserved, includeAllowed: includeAllowed, colorByOverride: colorOverride);
        }
        else
        {
            scene = policy.BuildDeclaredScene(reportsCopy.Values.ToArray(), colorByOverride: colorOverride);
        }

        if (!string.Equals(activeStatus, "all", StringComparison.OrdinalIgnoreCase)
            && Enum.TryParse<ActualEdgeStatus>(activeStatus, ignoreCase: true, out var parsedStatus))
        {
            var filteredEdges = scene.Edges.Where(e => e.Status == parsedStatus).ToArray();
            scene = scene.WithEdges(filteredEdges);
        }

        var activeFocusIds = new List<LayerId>();
        if (focusLayerIds is { Count: > 0 })
        {
            foreach (var rawFocus in focusLayerIds)
            {
                if (string.IsNullOrWhiteSpace(rawFocus)) continue;
                var candidate = new LayerId(rawFocus.Trim());
                if (scene.Nodes.Any(n => n.Id.Equals(candidate)) && !activeFocusIds.Contains(candidate))
                {
                    activeFocusIds.Add(candidate);
                }
            }

            if (activeFocusIds.Count > 0)
            {
                scene = ArchitecturePolicy.SliceSceneForLayers(scene, activeFocusIds);
            }
        }
        var activeFocusSet = activeFocusIds.Select(x => x.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var mermaidText = spec.HasErrors
            ? string.Empty
            : renderPipeline.Render(scene, RenderFormat.Elk).Text;
        var legend = spec.HasErrors
            ? new SceneLegend([], [])
            : ArchitectureSceneLegend.Build(scene);

        var primaryObserved = !string.IsNullOrWhiteSpace(activeEngine) && observedCopy.TryGetValue(activeEngine, out var eo)
            ? eo
            : observedCopy.Values.FirstOrDefault();

        var docMap = new Dictionary<(LayerId, LayerId), string>();
        foreach (var r in spec.AllowRules.Concat(spec.DenyRules))
        {
            if (!string.IsNullOrWhiteSpace(r.DocComment))
            {
                docMap[(r.From, r.To)] = r.DocComment;
            }
        }

        var layers = spec.Layers.Select(l =>
        {
            var stats = primaryObserved is not null && primaryObserved.LayerStats.TryGetValue(l.Id, out var st)
                ? st
                : new ObservedLayerStats(0, 0);
            var desc = spec.LayerDescriptions is not null && spec.LayerDescriptions.TryGetValue(l.Id, out var d) ? d : string.Empty;
            var group = !string.IsNullOrWhiteSpace(l.Group)
                ? l.Group
                : l.Kind is LayerKind.External or LayerKind.Api ? "Boundaries" : "Platform";
            var role = !string.IsNullOrWhiteSpace(l.Role) ? l.Role : l.Kind.ToString().ToLowerInvariant();
            return new PortalLayerRow(l.Id.Value, l.Kind.ToString(), group, role, desc, l.Patterns.Length, stats.ProjectCount, stats.TypeCount);
        }).ToList();

        var edges = scene.Edges.Select(e =>
        {
            docMap.TryGetValue((e.From, e.To), out var doc);
            return new PortalEdgeRow(
                e.From.Value,
                e.To.Value,
                e.Status.ToString(),
                e.ProjectCount,
                string.Join(", ", e.Projects),
                doc ?? string.Empty);
        }).ToList();

        var violations = new List<PortalViolationRow>();
        foreach (var (engName, report) in reportsCopy)
        {
            foreach (var res in report.Results)
            {
                if (res.Passed || res.Skipped)
                {
                    continue;
                }

                if (activeFocusSet.Count > 0
                    && !activeFocusSet.Contains(res.From?.Value ?? string.Empty)
                    && !activeFocusSet.Contains(res.To?.Value ?? string.Empty))
                {
                    continue;
                }

                var locationResolver = codeLocationResolvers?.FirstOrDefault();
                foreach (var v in res.Violations)
                {
                    var anchor = v.FormatAnchor();
                    var loc = locationResolver?.Resolve(anchor, solutionPath);
                    violations.Add(new PortalViolationRow(
                        res.RuleId,
                        engName,
                        res.From?.Value ?? string.Empty,
                        res.To?.Value ?? string.Empty,
                        v.ProjectName,
                        anchor,
                        v.TargetSymbol,
                        loc?.AbsoluteFilePath,
                        loc?.Line,
                        loc?.DisplayLocation ?? anchor));
                }
            }
        }

        var totalFailures = reportsCopy.Values.Sum(r => r.Results.Count(x => !x.Passed && !x.Skipped));

        return new ArchitecturePortalSnapshot(
            spec.Name,
            specPath,
            solutionPath,
            spec.HasErrors,
            errors,
            mermaidText,
            legend,
            activeColor,
            activeEngine,
            activeStatus,
            activeFocusIds.Select(x => x.Value).ToList(),
            spec.Layers.Count,
            spec.AllowRules.Count,
            spec.DenyRules.Count,
            totalFailures,
            availableEngines,
            layers,
            edges,
            violations);
    }
}
