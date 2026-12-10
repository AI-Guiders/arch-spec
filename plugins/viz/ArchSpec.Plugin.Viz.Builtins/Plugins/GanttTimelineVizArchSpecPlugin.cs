using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Plugin.Viz.Builtins.Components.GanttTimeline;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public sealed class GanttTimelineVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_gantt_timeline";

    public override string DisplayName => "Gantt timeline renderer";

    protected override string RendererId => VizPluginIds.GanttTimeline;

    protected override string RendererDisplayName => "Gantt (timeline)";

    protected override Type CardVizComponentType => typeof(GanttTimelineCardViz);

    protected override IVizPlugin CreateBackend() => new GanttTimelineVizBackend();
}
