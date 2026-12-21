using ArchSpec.Architecture;
using ArchSpec.Architecture.Render;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class ArchitectureRenderTests(ArchitectureOracleFixture fixture)
    : IClassFixture<ArchitectureOracleFixture>
{
    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(5, 2)]
    [InlineData(6, 3)]
    public void Architecture_beta_renderer_chains_junction_buses_without_port_collisions(
        int incomingCount,
        int expectedJunctions)
    {
        var nodes = new List<SceneNode>();
        var edges = new List<SceneEdge>();
        var hub = new LayerId("hub");

        for (var i = 1; i <= incomingCount; i++)
        {
            var lid = new LayerId($"n{i}");
            nodes.Add(new SceneNode(lid, LayerKind.Assembly, SceneGroup.Platform));
            edges.Add(new SceneEdge(lid, hub, ActualEdgeStatus.Denied, [$"N{i}"]));
        }
        nodes.Add(new SceneNode(hub, LayerKind.Api, SceneGroup.External));

        var scene = new ArchitectureScene("bus_test", IsActual: true, DarkCockpit: true, nodes, edges);
        var busGraph = MermaidArchitectureBetaRenderer.BuildBusGraph(scene);

        Assert.Equal(expectedJunctions, busGraph.Nodes.Count(n => n.Kind == BusNodeKind.Junction));

        var usedInputs = new HashSet<(string ToId, BusPort ToPort)>();
        foreach (var e in busGraph.Edges)
            Assert.True(usedInputs.Add((e.ToId, e.ToPort)), $"Port collision at {e.ToId}:{e.ToPort}");

        var abeta = fixture.RenderPipeline.Render(scene, RenderFormat.ArchitectureBeta).Text;
        Assert.Contains("junction bus_hub_0", abeta);
    }

    [Fact]
    public void Kernel_slices_declared_scene_to_focus_layer_and_neighbors()
    {
        var spec = fixture.Compiler.CompileProject(fixture.RepoSpecPath(Path.Combine("aspec-mspec", "aspec_mspec.asproj")));
        Assert.False(spec.HasErrors);

        var full = fixture.Kernel.BuildDeclaredScene(spec);
        var slice = fixture.Kernel.SliceSceneForLayer(full, new LayerId("arch_core"));

        Assert.All(slice.Edges, e => Assert.True(e.From == new LayerId("arch_core") || e.To == new LayerId("arch_core")));
        Assert.Contains(slice.Nodes, n => n.Id == new LayerId("arch_core"));
        Assert.Contains(slice.Nodes, n => n.Id == new LayerId("modeling_parse"));
        Assert.DoesNotContain(slice.Nodes, n => n.Id == new LayerId("ide_session"));

        var slices = fixture.Kernel.BuildLayerSlices(full);
        Assert.Contains(slices, s => s.LayerId == new LayerId("arch_core"));

        var elk = fixture.RenderPipeline.Render(full, RenderFormat.Elk).Text;
        Assert.Contains("classDef modeling fill:#a3c4f3", elk);
        Assert.Contains("classDef contract fill:#e2d3f3", elk);
        Assert.Contains("classDef plugin fill:#f3c7cc", elk);
        Assert.DoesNotContain("grp_Legend", elk);

        var legend = ArchitectureSceneLegend.Build(full);
        Assert.NotEmpty(legend.Nodes);
        Assert.NotEmpty(legend.Edges);
        Assert.Contains("[\"MSpec (guiders-fsharp)\"]", elk);
        Assert.Contains("arch_core[\"<b>arch_core</b><br/>Компилятор ASpec", elk);
        Assert.Contains(":::contract", elk);
    }
}
