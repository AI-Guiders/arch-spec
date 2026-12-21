using ArchSpec.Architecture;
using ArchSpec.Architecture.Render;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class ArchitecturePolicyTests(ArchitectureOracleFixture fixture)
    : IClassFixture<ArchitectureOracleFixture>
{
    [Fact]
    public void Deny_rule_and_diagram_renderer_report_real_dependency_violation()
    {
        var spec = fixture.LoadFixtureSpec("violating-execution-modeling.as");
        Assert.False(spec.HasErrors);

        var assemblies = fixture.AssemblyDiscovery.DiscoverFromDirectory(AppContext.BaseDirectory);
        var report = fixture.VerifyWith("archunitnet", spec, new ArchitectureEngineOptions(assemblies));

        Assert.False(report.Passed);
        Assert.Contains(report.Results, r => !r.Passed && r.From == new LayerId("execution") && r.To == new LayerId("modeling") && r.Violations.Count > 0);

        var scene = fixture.Kernel.BuildDeclaredScene(spec, [report]);
        var elk = fixture.RenderPipeline.Render(scene, RenderFormat.Elk).Text;
        var abeta = fixture.RenderPipeline.Render(scene, RenderFormat.ArchitectureBeta).Text;

        Assert.Contains("layout: elk", elk);
        Assert.Contains("DENIED", elk);
        Assert.Contains("architecture-beta", abeta);
        Assert.Contains("service execution", abeta);
    }

    [Fact]
    public void Default_deny_catches_undeclared_dependency_between_layers()
    {
        var spec = fixture.LoadFixtureSpec("default-deny.as");
        Assert.False(spec.HasErrors);
        Assert.Equal(Allowance.Deny, spec.DefaultPolicy);

        var assemblies = fixture.AssemblyDiscovery.DiscoverFromDirectory(AppContext.BaseDirectory);
        var report = fixture.VerifyWith("archunitnet", spec, new ArchitectureEngineOptions(assemblies));

        Assert.False(report.Passed);
        Assert.Contains(report.Results, r => !r.Passed && r.RuleId.StartsWith("default_deny", StringComparison.Ordinal));
    }

    [Fact]
    public void ArchitectureKernel_accepts_stub_probe_via_di()
    {
        var spec = fixture.LoadFixtureSpec("pure-domain-policy.as");
        Assert.False(spec.HasErrors);

        var coreId = new LayerId("core");
        var appId = new LayerId("app");

        var observed = new ObservedArchitecture(
            EngineName: "stub",
            LoadedAssemblyCount: 2,
            LoadedTypeCount: 10,
            LayerStats: new Dictionary<LayerId, ObservedLayerStats>
            {
                [coreId] = new(1, 5),
                [appId] = new(1, 5),
            },
            Edges:
            [
                new ObservedLayerEdge(appId, coreId, ["Pure.App"], []),
                new ObservedLayerEdge(coreId, appId, ["Pure.Core"], [new ViolationWitness("Pure.Core", "Pure.App.Service")]),
            ],
            ProjectGraph: new ObservedDependencyGraph(
                new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Pure.App"] = ["Pure.Core"],
                    ["Pure.Core"] = ["Pure.App"],
                },
                new Dictionary<string, IReadOnlySet<LayerId>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Pure.App"] = new HashSet<LayerId> { appId },
                    ["Pure.Core"] = new HashSet<LayerId> { coreId },
                }),
            Warnings: []);

        var stubKernel = new ArchitectureKernel([new StubEngine(observed)]);
        var reports = stubKernel.Verify(spec, new ArchitectureKernelRequest(["stub"]));
        var report = Assert.Single(reports);

        Assert.False(report.Passed);
        Assert.Contains(report.Results, r => !r.Passed && r.RuleId == "default_deny core -> app");
        Assert.Contains(report.Results, r => !r.Passed && r.RuleId == "no_cycles");

        var darkScene = stubKernel.BuildActualScene(spec, new ArchitectureKernelRequest(["stub"]));
        var edge = Assert.Single(darkScene.Edges);
        Assert.Equal(coreId, edge.From);
        Assert.Equal(appId, edge.To);
        Assert.Equal(ActualEdgeStatus.Denied, edge.Status);
    }

    private sealed class StubEngine(ObservedArchitecture observed) : IArchitectureEngine
    {
        public string Name => observed.EngineName;
        public bool RequiresCompiledAssemblies => false;
        public ObservedArchitecture Observe(IReadOnlyList<LayerDef> layers, ArchitectureEngineOptions options) => observed;
    }
}
