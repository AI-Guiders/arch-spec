using System.Text;

namespace ArchSpec.Architecture.Render;

public enum BusPort
{
    L,
    R,
    T,
    B,
}

public enum BusNodeKind
{
    Service,
    Junction,
}

public sealed record BusGroup(
    string Id,
    string Title,
    string Icon);

public sealed record BusNode(
    string Id,
    string Label,
    string Icon,
    BusNodeKind Kind,
    string GroupId);

public sealed record BusEdge(
    string FromId,
    BusPort FromPort,
    string ToId,
    BusPort ToPort);

public sealed record BusLayoutGraph(
    IReadOnlyList<BusGroup> Groups,
    IReadOnlyList<BusNode> Nodes,
    IReadOnlyList<BusEdge> Edges);

public sealed class MermaidArchitectureBetaRenderer : IArchitectureSceneRenderer
{
    public RenderFormat Format => RenderFormat.ArchitectureBeta;

    public RenderResult Render(ArchitectureScene scene)
    {
        if (scene.IsAllClear)
            return new RenderResult("abeta", "");

        var busGraph = BuildBusGraph(scene);
        return new RenderResult("abeta", PrintBusGraph(busGraph));
    }

    public static BusLayoutGraph BuildBusGraph(ArchitectureScene scene)
    {
        var incomingViolations = new Dictionary<LayerId, int>();
        var incomingEdges = new Dictionary<LayerId, List<SceneEdge>>();
        foreach (var e in scene.Edges)
        {
            if (e.Status == ActualEdgeStatus.Denied)
                incomingViolations[e.To] = incomingViolations.TryGetValue(e.To, out var v) ? v + e.ProjectCount : e.ProjectCount;

            if (!incomingEdges.TryGetValue(e.To, out var list))
            {
                list = [];
                incomingEdges[e.To] = list;
            }
            list.Add(e);
        }

        var groups = new List<BusGroup>();
        var nodes = new List<BusNode>();
        var groupIdByLayer = new Dictionary<LayerId, string>();

        foreach (var grp in scene.Nodes.GroupBy(n => n.Group))
        {
            var grpId = MermaidElkRenderer.SanitizeId($"grp_{grp.Key}");
            var grpIcon = grp.Key == SceneGroup.Boundaries ? "internet" : "server";
            groups.Add(new BusGroup(grpId, grp.Key.ToString(), grpIcon));

            foreach (var node in grp)
            {
                groupIdByLayer[node.Id] = grpId;
                var svcId = MermaidElkRenderer.SanitizeId(node.Id.Value);
                var icon = node.Kind switch
                {
                    LayerKind.Api => "database",
                    LayerKind.External => "internet",
                    _ => "server",
                };
                var label = incomingViolations.TryGetValue(node.Id, out var violProj) && violProj > 0
                    ? $"{node.Id.Value} ({violProj} viol)"
                    : node.Id.Value;
                nodes.Add(new BusNode(svcId, label, icon, BusNodeKind.Service, grpId));
            }
        }

        var edges = new List<BusEdge>();
        foreach (var (targetId, edgesToTarget) in incomingEdges.OrderBy(k => k.Key.Value, StringComparer.OrdinalIgnoreCase))
        {
            var targetSvc = MermaidElkRenderer.SanitizeId(targetId.Value);
            var grpId = groupIdByLayer.TryGetValue(targetId, out var g) ? g : groups[0].Id;

            if (edgesToTarget.Count == 1)
            {
                var fromSvc = MermaidElkRenderer.SanitizeId(edgesToTarget[0].From.Value);
                edges.Add(new BusEdge(fromSvc, BusPort.R, targetSvc, BusPort.L));
                continue;
            }

            // First junction accepts 3 inputs (L, T, B); each chained junction accepts 2 more (T, B).
            var k = edgesToTarget.Count;
            var busCount = k <= 3 ? 1 : 1 + ((k - 3 + 1) / 2);
            var busChain = new List<string>(busCount);
            for (var b = 0; b < busCount; b++)
            {
                var jId = $"bus_{targetSvc}_{b}";
                busChain.Add(jId);
                nodes.Add(new BusNode(jId, "", "", BusNodeKind.Junction, grpId));
            }

            for (var b = 0; b < busChain.Count - 1; b++)
                edges.Add(new BusEdge(busChain[b], BusPort.R, busChain[b + 1], BusPort.L));
            edges.Add(new BusEdge(busChain[^1], BusPort.R, targetSvc, BusPort.L));

            BusPort[] firstPorts = [BusPort.L, BusPort.T, BusPort.B];
            BusPort[] tailPorts = [BusPort.T, BusPort.B];
            for (var idx = 0; idx < k; idx++)
            {
                var fromSvc = MermaidElkRenderer.SanitizeId(edgesToTarget[idx].From.Value);
                int busIdx;
                BusPort toPort;
                if (idx < 3)
                {
                    busIdx = 0;
                    toPort = firstPorts[idx];
                }
                else
                {
                    var rem = idx - 3;
                    busIdx = 1 + (rem / 2);
                    toPort = tailPorts[rem % 2];
                }

                var fromPort = toPort switch
                {
                    BusPort.T => BusPort.B,
                    BusPort.B => BusPort.T,
                    _ => BusPort.R,
                };
                edges.Add(new BusEdge(fromSvc, fromPort, busChain[busIdx], toPort));
            }
        }

        return new BusLayoutGraph(groups, nodes, edges);
    }

    public static string PrintBusGraph(BusLayoutGraph graph)
    {
        var sb = new StringBuilder();
        sb.AppendLine("architecture-beta");

        var nodesByGroup = graph.Nodes.ToLookup(n => n.GroupId, StringComparer.Ordinal);
        foreach (var grp in graph.Groups)
        {
            sb.AppendLine($"  group {grp.Id}({grp.Icon})[{grp.Title}]");
            foreach (var svc in nodesByGroup[grp.Id].Where(n => n.Kind == BusNodeKind.Service))
                sb.AppendLine($"    service {svc.Id}({svc.Icon})[{svc.Label}] in {grp.Id}");
        }

        foreach (var j in graph.Nodes.Where(n => n.Kind == BusNodeKind.Junction))
            sb.AppendLine($"  junction {j.Id} in {j.GroupId}");

        foreach (var e in graph.Edges)
            sb.AppendLine($"  {e.FromId}:{e.FromPort} --> {e.ToPort}:{e.ToId}");

        return sb.ToString();
    }
}
