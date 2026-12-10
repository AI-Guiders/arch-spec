using System.IO.Enumeration;

namespace ArchSpec.Architecture;

public static class LayerMatcher
{
    public static bool MatchesNamespaceOrGlob(string pattern, string target)
    {
        if (pattern.Contains('*') || pattern.Contains('?'))
            return MatchesGlob(pattern, target);

        return string.Equals(target, pattern, StringComparison.OrdinalIgnoreCase)
            || target.StartsWith(pattern + ".", StringComparison.OrdinalIgnoreCase);
    }

    public static bool MatchesGlob(string pattern, string value) =>
        FileSystemName.MatchesSimpleExpression(pattern.AsSpan(), value.AsSpan(), ignoreCase: true);
}

public static class CycleDetector
{
    public static IReadOnlyList<IReadOnlyList<TNode>> FindCyclePaths<TNode>(
        IReadOnlyDictionary<TNode, HashSet<TNode>> graph,
        IComparer<TNode> orderComparer)
        where TNode : notnull
    {
        var state = new Dictionary<TNode, int>();
        var stack = new List<TNode>();
        var cycles = new List<IReadOnlyList<TNode>>();

        void Dfs(TNode node)
        {
            state[node] = 1;
            stack.Add(node);

            if (graph.TryGetValue(node, out var neighbors))
            {
                foreach (var next in neighbors.OrderBy(n => n, orderComparer))
                {
                    state.TryGetValue(next, out var s);
                    if (s == 1)
                    {
                        var startIdx = stack.IndexOf(next);
                        if (startIdx >= 0)
                            cycles.Add([.. stack.Skip(startIdx), next]);
                    }
                    else if (s == 0)
                    {
                        Dfs(next);
                    }
                }
            }

            stack.RemoveAt(stack.Count - 1);
            state[node] = 2;
        }

        foreach (var node in graph.Keys.OrderBy(k => k, orderComparer))
        {
            if (!state.ContainsKey(node))
                Dfs(node);
        }

        return cycles;
    }

    public static List<string> FindCycles(Dictionary<string, HashSet<string>> graph) =>
        FindCyclePaths(graph, StringComparer.OrdinalIgnoreCase)
            .Select(p => string.Join(" -> ", p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToList();
}
