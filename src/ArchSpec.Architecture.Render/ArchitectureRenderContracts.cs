namespace ArchSpec.Architecture.Render;

public enum RenderFormat
{
    Elk,
    ArchitectureBeta,
}

public sealed record RenderResult(
    string Format,
    string Text);

public sealed record LegendNodeEntry(
    string ClassId,
    string Fill,
    string Stroke,
    string TextColor,
    string Label);

public sealed record LegendEdgeEntry(
    ActualEdgeStatus Status,
    string Stroke,
    bool Dashed,
    int StrokeWidthPx,
    string Label);

public sealed record SceneLegend(
    IReadOnlyList<LegendNodeEntry> Nodes,
    IReadOnlyList<LegendEdgeEntry> Edges)
{
    public bool IsEmpty => Nodes.Count == 0 && Edges.Count == 0;
}

public readonly record struct EdgeVisualStyle(
    string? Stroke,
    bool Dashed,
    int StrokeWidthPx,
    string LegendLabel);

public static class ArchitectureEdgeStyle
{
    public static EdgeVisualStyle For(ActualEdgeStatus status, bool isActual) => status switch
    {
        ActualEdgeStatus.Allowed => new EdgeVisualStyle(
            isActual ? "#2e7d32" : null,
            Dashed: false,
            StrokeWidthPx: 2,
            LegendLabel: "Allowed"),
        ActualEdgeStatus.Denied => new EdgeVisualStyle(
            "#c62828",
            Dashed: true,
            StrokeWidthPx: 3,
            LegendLabel: "Denied"),
        ActualEdgeStatus.Undeclared => new EdgeVisualStyle(
            "#ef6c00",
            Dashed: true,
            StrokeWidthPx: 2,
            LegendLabel: "Undeclared"),
        _ => new EdgeVisualStyle(null, Dashed: false, StrokeWidthPx: 1, LegendLabel: status.ToString()),
    };
}

public static class ArchitectureSceneLegend
{
    public static SceneLegend Build(ArchitectureScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);

        var nodes = new List<LegendNodeEntry>();
        var seenClasses = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in scene.Nodes)
        {
            if (node.Style is { } st && seenClasses.Add(st.ClassId))
                nodes.Add(new LegendNodeEntry(st.ClassId, st.Fill, st.Stroke, st.Color, st.LegendLabel));
        }

        var edges = new List<LegendEdgeEntry>();
        var seenStatuses = new HashSet<ActualEdgeStatus>();
        foreach (var edge in scene.Edges)
        {
            if (!seenStatuses.Add(edge.Status))
                continue;

            var visual = ArchitectureEdgeStyle.For(edge.Status, scene.IsActual);
            edges.Add(new LegendEdgeEntry(
                edge.Status,
                visual.Stroke ?? "#64748b",
                visual.Dashed,
                visual.StrokeWidthPx,
                visual.LegendLabel));
        }

        return new SceneLegend(nodes, edges);
    }
}

public interface IArchitectureSceneRenderer
{
    RenderFormat Format { get; }
    RenderResult Render(ArchitectureScene scene);
}

public interface IArchitectureRenderPipeline
{
    RenderResult Render(ArchitectureScene scene, RenderFormat format = RenderFormat.Elk);
}
