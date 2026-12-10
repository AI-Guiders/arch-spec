using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Plugin.Viz.Builtins.Components.ChartJs;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public sealed class ChartJsVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_chartjs";

    public override string DisplayName => "Chart.js renderer";

    protected override string RendererId => VizPluginIds.ChartJs;

    protected override string RendererDisplayName => "Chart";

    protected override Type CardVizComponentType => typeof(ChartJsCardViz);

    protected override Type? PluginHeadComponentType => typeof(VizBuiltinsHead);

    protected override Type? PluginScriptsComponentType => typeof(VizBuiltinsScripts);

    protected override IVizPlugin CreateBackend() => new ChartJsVizBackend();

    public override void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        base.RegisterContributors(registry);
        registry.RegisterPluginComponent(
            ArchSpecPluginComponents.CardDiagram,
            typeof(Components.Hosting.CardVizHost));
    }
}
