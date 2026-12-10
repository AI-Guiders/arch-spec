using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Plugin.Viz.Builtins.Components.CssGrid;
using ArchSpec.Plugin.Viz.Builtins.Components.Matrix;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public sealed class CssGridVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_css_grid";

    public override string DisplayName => "Matrix CSS grid renderer (legacy)";

    protected override string RendererId => VizPluginIds.CssGrid;

    protected override string RendererDisplayName => "Matrix (CSS grid, legacy)";

    protected override Type CardVizComponentType => typeof(CssGridCardViz);

    protected override Type? CardToolbarComponentType => typeof(MatrixLabelToolbar);

    protected override IVizPlugin CreateBackend() => new CssGridVizBackend();
}
