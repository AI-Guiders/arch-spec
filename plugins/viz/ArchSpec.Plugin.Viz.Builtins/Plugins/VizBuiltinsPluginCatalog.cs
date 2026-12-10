using ArchSpec.Abstractions.Plugins;

namespace ArchSpec.Plugin.Viz.Builtins.Plugins;

public static class VizBuiltinsPluginCatalog
{
    public static IReadOnlyList<IArchSpecPlugin> CreateAll() =>
    [
        new ChartJsVizArchSpecPlugin(),
        new MatrixCanvasVizArchSpecPlugin(),
        new CssGridVizArchSpecPlugin(),
        new TableHtmlVizArchSpecPlugin(),
        new ScalarHtmlVizArchSpecPlugin(),
        new GanttHtmlVizArchSpecPlugin(),
        new GanttTimelineVizArchSpecPlugin(),
    ];
}
