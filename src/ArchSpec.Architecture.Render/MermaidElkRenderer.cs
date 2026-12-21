using System.Text;

namespace ArchSpec.Architecture.Render;

public sealed class MermaidElkRenderer : IArchitectureSceneRenderer
{
    public RenderFormat Format => RenderFormat.Elk;

    public RenderResult Render(ArchitectureScene scene)
    {
        if (scene.IsAllClear)
            return new RenderResult("elk", "");

        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.AppendLine("config:");
        sb.AppendLine("  layout: elk");
        sb.AppendLine("---");
        sb.AppendLine("flowchart LR");

        var connectedIds = new HashSet<LayerId>();
        foreach (var e in scene.Edges)
        {
            connectedIds.Add(e.From);
            connectedIds.Add(e.To);
        }

        var visibleNodes = scene.Nodes
            .Where(n => n.Kind is not (LayerKind.External or LayerKind.Api) || connectedIds.Contains(n.Id))
            .ToArray();

        var usedStyles = new Dictionary<string, NodeStyle>(StringComparer.Ordinal);
        foreach (var node in visibleNodes)
        {
            if (node.Style is { } st)
                usedStyles.TryAdd(st.ClassId, st);
        }

        foreach (var st in usedStyles.Values)
            sb.AppendLine($"  classDef {st.ClassId} fill:{st.Fill},stroke:{st.Stroke},color:{st.Color}");

        var groups = visibleNodes
            .GroupBy(n => n.Group)
            .ToArray();

        if (groups.Length > 1)
        {
            foreach (var grp in groups)
            {
                var grpId = SanitizeId($"grp_{grp.Key.Value}");
                sb.AppendLine($"  subgraph {grpId}[\"{grp.Key.Value}\"]");
                foreach (var node in grp)
                    sb.AppendLine($"    {FormatNodeDeclaration(node)}");
                sb.AppendLine("  end");
            }
        }
        else
        {
            foreach (var node in visibleNodes)
                sb.AppendLine($"  {FormatNodeDeclaration(node)}");
        }

        AppendEdges(sb, scene);
        return new RenderResult("elk", sb.ToString());
    }

    private static string FormatNodeDeclaration(SceneNode node)
    {
        var id = SanitizeId(node.Id.Value);
        var label = FormatNodeLabel(node);
        return node.Style is { } st
            ? $"{id}[\"{label}\"]:::{st.ClassId}"
            : $"{id}[\"{label}\"]";
    }

    private static void AppendEdges(StringBuilder sb, ArchitectureScene scene)
    {
        for (var i = 0; i < scene.Edges.Count; i++)
        {
            var edge = scene.Edges[i];
            var from = SanitizeId(edge.From.Value);
            var to = SanitizeId(edge.To.Value);
            var countLabel = edge.ProjectCount > 0 ? $"{edge.ProjectCount} proj" : "";

            var edgeStyle = ArchitectureEdgeStyle.For(edge.Status, scene.IsActual);
            switch (edge.Status)
            {
                case ActualEdgeStatus.Allowed:
                    if (string.IsNullOrEmpty(countLabel))
                        sb.AppendLine($"  {from} --> {to}");
                    else
                        sb.AppendLine($"  {from} -->|\"{countLabel}\"| {to}");
                    if (edgeStyle.Stroke is not null)
                        sb.AppendLine($"  linkStyle {i} stroke:{edgeStyle.Stroke},stroke-width:{edgeStyle.StrokeWidthPx}px;");
                    break;

                case ActualEdgeStatus.Denied:
                    var vLabel = string.IsNullOrEmpty(countLabel) ? "DENIED" : $"DENIED ({countLabel})";
                    sb.AppendLine($"  {from} -. \"{vLabel}\" .-> {to}");
                    sb.AppendLine($"  linkStyle {i} stroke:{edgeStyle.Stroke},stroke-width:{edgeStyle.StrokeWidthPx}px;");
                    break;

                case ActualEdgeStatus.Undeclared:
                    var uLabel = string.IsNullOrEmpty(countLabel) ? "undeclared" : $"undeclared ({countLabel})";
                    sb.AppendLine($"  {from} -. \"{uLabel}\" .-> {to}");
                    sb.AppendLine($"  linkStyle {i} stroke:{edgeStyle.Stroke},stroke-width:{edgeStyle.StrokeWidthPx}px;");
                    break;
            }
        }
    }

    private static string FormatNodeLabel(SceneNode node)
    {
        if (string.IsNullOrWhiteSpace(node.Description))
            return node.Id.Value;

        var desc = node.Description.Trim().Replace("\"", "&quot;", StringComparison.Ordinal);
        return $"<b>{node.Id.Value}</b><br/>{desc}";
    }

    internal static string SanitizeId(string raw) =>
        new(raw.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
}
