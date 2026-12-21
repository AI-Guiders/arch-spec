namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.IO.Enumeration
open System.Linq

[<AbstractClass; Sealed>]
type LayerMatcher =
    static member MatchesNamespaceOrGlob(pattern: string, target: string) =
        if pattern.Contains('*') || pattern.Contains('?') then
            LayerMatcher.MatchesGlob(pattern, target)
        else
            StringComparer.OrdinalIgnoreCase.Equals(target, pattern)
            || target.StartsWith(pattern + ".", StringComparison.OrdinalIgnoreCase)

    static member MatchesGlob(pattern: string, value: string) =
        FileSystemName.MatchesSimpleExpression(pattern.AsSpan(), value.AsSpan(), ignoreCase = true)

[<AbstractClass; Sealed>]
type CycleDetector =
    static member FindCyclePaths<'TNode when 'TNode: equality>(
        graph: IReadOnlyDictionary<'TNode, HashSet<'TNode>>,
        orderComparer: IComparer<'TNode>
    ) : IReadOnlyList<IReadOnlyList<'TNode>> =
        let state = Dictionary<'TNode, int>()
        let stack = ResizeArray<'TNode>()
        let cycles = ResizeArray<IReadOnlyList<'TNode>>()

        let rec dfs (node: 'TNode) =
            state[node] <- 1
            stack.Add(node)

            match graph.TryGetValue(node) with
            | true, neighbors ->
                for next in neighbors.OrderBy((fun n -> n), orderComparer) do
                    let s =
                        match state.TryGetValue(next) with
                        | true, v -> v
                        | false, _ -> 0
                    if s = 1 then
                        let startIdx = stack.IndexOf(next)
                        if startIdx >= 0 then
                            let cycle = ResizeArray<'TNode>(stack.Count - startIdx + 1)
                            for i = startIdx to stack.Count - 1 do
                                cycle.Add(stack[i])
                            cycle.Add(next)
                            cycles.Add(cycle.ToArray() :> IReadOnlyList<'TNode>)
                    elif s = 0 then
                        dfs next
            | false, _ -> ()

            stack.RemoveAt(stack.Count - 1)
            state[node] <- 2

        for node in graph.Keys.OrderBy((fun k -> k), orderComparer) do
            if not (state.ContainsKey(node)) then
                dfs node

        cycles.ToArray() :> IReadOnlyList<IReadOnlyList<'TNode>>

    static member FindCycles(graph: Dictionary<string, HashSet<string>>) : List<string> =
        CycleDetector.FindCyclePaths(graph, StringComparer.OrdinalIgnoreCase)
        |> Seq.map (fun p -> String.Join(" -> ", p))
        |> Seq.distinctBy (fun s -> s.ToLowerInvariant())
        |> Seq.truncate 20
        |> fun seq -> List<string>(seq)
