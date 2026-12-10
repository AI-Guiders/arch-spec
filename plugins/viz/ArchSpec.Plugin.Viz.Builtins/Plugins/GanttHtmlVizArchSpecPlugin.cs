using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Plugin.Viz.Builtins.Components.GanttHtml;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public sealed class GanttHtmlVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_gantt_html";

    public override string DisplayName => "Gantt compact renderer";

    protected override string RendererId => VizPluginIds.GanttHtml;

    protected override string RendererDisplayName => "Gantt (compact)";

    protected override Type CardVizComponentType => typeof(GanttCardViz);

    protected override IVizPlugin CreateBackend() => new GanttHtmlVizBackend();
}
