using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Plugin.Viz.Builtins.Components.ScalarHtml;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public sealed class ScalarHtmlVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_scalar_html";

    public override string DisplayName => "Scalar HTML renderer";

    protected override string RendererId => VizPluginIds.ScalarHtml;

    protected override string RendererDisplayName => "Scalar";

    protected override Type CardVizComponentType => typeof(ScalarHtmlCardViz);

    protected override IVizPlugin CreateBackend() => new ScalarHtmlVizBackend();
}
