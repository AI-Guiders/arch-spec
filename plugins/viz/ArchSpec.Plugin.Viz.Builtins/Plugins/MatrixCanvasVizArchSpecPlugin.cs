using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Plugin.Viz.Builtins.Components.Matrix;
using ArchSpec.Plugin.Viz.Builtins.Components.MatrixCanvas;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public sealed class MatrixCanvasVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_matrix_canvas";

    public override string DisplayName => "Matrix canvas renderer";

    protected override string RendererId => VizPluginIds.MatrixCanvas;

    protected override string RendererDisplayName => "Matrix (canvas)";

    protected override Type CardVizComponentType => typeof(MatrixCanvasCardViz);

    protected override Type? CardToolbarComponentType => typeof(MatrixLabelToolbar);

    protected override IVizPlugin CreateBackend() => new MatrixCanvasVizBackend();

    public override void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        base.RegisterContributors(registry);

        // ADR-0107: the click-source vocabulary this diagram family renders.
        registry.AddClickSource(new ClickSourceContributorDescriptor(Id, MatrixClickSources.Cell));
        registry.AddClickSource(new ClickSourceContributorDescriptor(Id, MatrixClickSources.CategoryItem));
    }
}
