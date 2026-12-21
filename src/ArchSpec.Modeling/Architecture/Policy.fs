namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.Linq
open System.Numerics
open System.Runtime.InteropServices
open AIGuiders.Platform.Modeling.LanguageIntelligence.Relations

[<Sealed>]
type private EffectiveRule(fromLayer: LayerId, toLayer: LayerId, kindLabel: string, docComment: string | null) =
    member _.From = fromLayer
    member _.To = toLayer
    member _.KindLabel = kindLabel
    member _.DocComment = docComment

[<Sealed>]
type ArchitecturePolicy(spec: ArchitectureSpec) =
    do
        if isNull (box spec) then
            nullArg (nameof spec)

    let layers = spec.Layers
    do
        if layers.Count > 64 then
            raise (NotSupportedException($"ArchitecturePolicy supports up to 64 layers (got {layers.Count})."))

    let indexById = Dictionary<LayerId, int>(layers.Count)
    let mutable internalMask = 0UL
    do
        for i = 0 to layers.Count - 1 do
            indexById[layers[i].Id] <- i
            if layers[i].Kind = LayerKind.Assembly || layers[i].Kind = LayerKind.Namespace then
                internalMask <- internalMask ||| (1UL <<< i)

    let allowedMask = Array.zeroCreate<uint64> layers.Count
    let deniedMask = Array.zeroCreate<uint64> layers.Count
    let defaultDenyMask = Array.zeroCreate<uint64> layers.Count
    let rules = ResizeArray<EffectiveRule>()
    let invalidRuleResults = ResizeArray<ArchCheckResult>()

    static let enumerateBits (mask: uint64) =
        seq {
            let mutable m = mask
            while m <> 0UL do
                let bitIndex = BitOperations.TrailingZeroCount(m)
                yield bitIndex
                m <- m &&& (m - 1UL)
        }

    do
        for allow in spec.AllowRules do
            match indexById.TryGetValue(allow.From), indexById.TryGetValue(allow.To) with
            | (true, fIdx), (true, tIdx) ->
                allowedMask[fIdx] <- allowedMask[fIdx] ||| (1UL <<< tIdx)
            | _ -> ()

        for deny in spec.DenyRules do
            match indexById.TryGetValue(deny.From), indexById.TryGetValue(deny.To) with
            | (true, fIdx), (true, tIdx) ->
                deniedMask[fIdx] <- deniedMask[fIdx] ||| (1UL <<< tIdx)
                rules.Add(EffectiveRule(deny.From, deny.To, "deny", deny.DocComment))
            | _ ->
                invalidRuleResults.Add(
                    ArchCheckResult(
                        $"deny {deny.From} -> {deny.To}",
                        Nullable(deny.From),
                        Nullable(deny.To),
                        false,
                        false,
                        $"Unknown layer in deny rule '{deny.From} -> {deny.To}'.",
                        deny.DocComment,
                        Array.empty))

        if spec.DefaultPolicy = Allowance.Deny then
            for fIdx in enumerateBits internalMask do
                let selfBit = 1UL <<< fIdx
                defaultDenyMask[fIdx] <- internalMask &&& (~~~selfBit) &&& (~~~allowedMask[fIdx])
                for tIdx in enumerateBits (defaultDenyMask[fIdx] &&& (~~~deniedMask[fIdx])) do
                    rules.Add(EffectiveRule(layers[fIdx].Id, layers[tIdx].Id, "default_deny", null))

    let descriptionFor (id: LayerId) : string | null =
        if isNull spec.LayerDescriptions then
            null
        else
            match spec.LayerDescriptions.TryGetValue(id) with
            | true, desc -> desc
            | false, _ -> null

    let groupForLayer (layer: LayerDef) =
        if not (String.IsNullOrWhiteSpace(layer.Group)) then
            SceneGroup(layer.Group)
        elif layer.Kind = LayerKind.External || layer.Kind = LayerKind.Api then
            SceneGroup.External
        else
            SceneGroup.Platform

    let tryLookup (props: IReadOnlyDictionary<string, string>) (key: string) : string | null =
        match props.TryGetValue(key) with
        | true, v when not (String.IsNullOrWhiteSpace(v)) -> v.Trim()
        | _ -> null

    let tryPickFromColorList (props: IReadOnlyDictionary<string, string>) (key: string) : string | null =
        match props.TryGetValue("colors") with
        | true, listRaw when not (String.IsNullOrWhiteSpace(listRaw)) ->
            let items = listRaw.Split(',', StringSplitOptions.RemoveEmptyEntries ||| StringSplitOptions.TrimEntries)
            if items.Length = 0 then
                null
            else
                let idx = Math.Abs(StringComparer.OrdinalIgnoreCase.GetHashCode(key)) % items.Length
                items[idx]
        | _ -> null

    let sanitizeClassId (raw: string) =
        let chars =
            raw.Trim().ToLowerInvariant()
            |> Seq.map (fun c -> if Char.IsLetterOrDigit(c) || c = '_' then c else '_')
            |> Seq.toArray
        if chars.Length = 0 then "cls" else String(chars)

    let resolveLegendLabel (key: string) =
        if isNull spec.LegendTexts then
            key
        else
            match spec.LegendTexts.TryGetValue($"legend.{key}") with
            | true, label when not (String.IsNullOrWhiteSpace(label)) -> label
            | _ ->
                match spec.LegendTexts.TryGetValue(key) with
                | true, raw when not (String.IsNullOrWhiteSpace(raw)) -> raw
                | _ -> key

    let resolveNodeStyle (layer: LayerDef) (group: SceneGroup) (axis: ColorByAxis) : NodeStyle | null =
        let props = spec.PaletteColors
        if isNull props || props.Count = 0 then
            null
        else
            let key =
                match axis with
                | ColorByAxis.Role ->
                    if not (String.IsNullOrWhiteSpace(layer.Role)) then
                        layer.Role.Trim()
                    else
                        layer.Kind.ToString().ToLowerInvariant()
                | ColorByAxis.Kind -> layer.Kind.ToString().ToLowerInvariant()
                | ColorByAxis.Group -> group.Value
                | ColorByAxis.Layer -> layer.Id.Value
                | _ -> layer.Kind.ToString().ToLowerInvariant()

            let fill =
                match tryLookup props key with
                | null ->
                    match tryPickFromColorList props key with
                    | null -> tryLookup props "default"
                    | v -> v
                | v -> v

            if String.IsNullOrWhiteSpace(fill) then
                null
            else
                let stroke =
                    match tryLookup props $"{key}.stroke" with
                    | null ->
                        match tryLookup props "default.stroke" with
                        | null -> fill
                        | v -> v
                    | v -> v

                let color =
                    match tryLookup props $"{key}.color" with
                    | null ->
                        match tryLookup props "default.color" with
                        | null -> stroke
                        | v -> v
                    | v -> v

                let legendLabel = resolveLegendLabel key
                let classId = sanitizeClassId key
                NodeStyle(classId, fill, stroke, color, legendLabel)

    let buildNode (layer: LayerDef) (axis: ColorByAxis) =
        let group = groupForLayer layer
        let style = resolveNodeStyle layer group axis
        SceneNode(layer.Id, layer.Kind, group, descriptionFor layer.Id, layer.Role, style)

    let evaluateCycles (projectGraph: ObservedDependencyGraph) =
        seq {
            let targetIds =
                match spec.CycleScope with
                | CycleScope.Disabled -> Seq.empty
                | CycleScope.AllInternal ->
                    layers
                    |> Seq.filter (fun l -> l.Kind = LayerKind.Assembly || l.Kind = LayerKind.Namespace)
                    |> Seq.map (fun l -> l.Id)
                | CycleScope.Layers ids -> ids :> seq<LayerId>

            let scopedLayers = HashSet<LayerId>()
            let mutable unknownId: LayerId option = None
            for id in targetIds do
                if unknownId.IsNone then
                    if not (indexById.ContainsKey(id)) then
                        unknownId <- Some id
                    else
                        scopedLayers.Add(id) |> ignore

            match unknownId with
            | Some id ->
                yield ArchCheckResult(
                    $"no_cycles {id}",
                    Nullable(),
                    Nullable(),
                    false,
                    false,
                    $"Unknown layer '{id}' in invariants.no_cycles.",
                    null,
                    Array.empty)
            | None ->
                let scopedNodes =
                    projectGraph.LayersByProject
                    |> Seq.filter (fun kv -> kv.Value |> Seq.exists scopedLayers.Contains)
                    |> Seq.map (fun kv -> kv.Key)
                    |> fun s -> HashSet<string>(s, StringComparer.OrdinalIgnoreCase)

                let scopedEdges = Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
                for node in scopedNodes do
                    scopedEdges[node] <- HashSet<string>(StringComparer.OrdinalIgnoreCase)

                for node in scopedNodes do
                    match projectGraph.EdgesByProject.TryGetValue(node) with
                    | true, targets ->
                        let adj = scopedEdges[node]
                        for target in targets do
                            if not (StringComparer.OrdinalIgnoreCase.Equals(node, target)) && scopedNodes.Contains(target) then
                                adj.Add(target) |> ignore
                    | false, _ -> ()

                let cycles = CycleDetector.FindCycles(scopedEdges)
                if cycles.Count = 0 then
                    yield ArchCheckResult(
                        "no_cycles",
                        Nullable(),
                        Nullable(),
                        true,
                        false,
                        $"PASS no_cycles ({scopedNodes.Count} units checked)",
                        null,
                        Array.empty)
                else
                    let witnesses =
                        cycles
                        |> Seq.map (fun c -> ViolationWitness("cycle", c, Unchecked.defaultof<RelationSpec>, c))
                        |> Seq.toArray
                    yield ArchCheckResult(
                        "no_cycles",
                        Nullable(),
                        Nullable(),
                        false,
                        false,
                        $"FAIL no_cycles ({cycles.Count} cycle(s) found)",
                        null,
                        witnesses)
        }

    let rec evaluatePipeline (edgeByPair: Dictionary<struct (LayerId * LayerId), ObservedLayerEdge>) (p: PipelineDef) : seq<ArchCheckResult> =
        seq {
            let graph = Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
            for e in p.Edges do
                let adj =
                    match graph.TryGetValue(e.From) with
                    | true, s -> s
                    | false, _ ->
                        let s = HashSet<string>(StringComparer.OrdinalIgnoreCase)
                        graph[e.From] <- s
                        s
                adj.Add(e.To) |> ignore

            let cycles = CycleDetector.FindCycles(graph)
            if cycles.Count > 0 then
                let witnesses = cycles |> Seq.map (fun c -> ViolationWitness("pipeline", c, Unchecked.defaultof<RelationSpec>, c)) |> Seq.toArray
                yield ArchCheckResult($"pipeline_dag {p.Id}", Nullable(), Nullable(), false, false, $"FAIL pipeline_dag {p.Id} ({cycles.Count} cycle(s))", null, witnesses)
            else
                yield ArchCheckResult($"pipeline_dag {p.Id}", Nullable(), Nullable(), true, false, $"PASS pipeline_dag {p.Id} ({p.Nodes.Count} nodes)", null, Array.empty)

            let layerByNode =
                p.Nodes
                |> Seq.choose (function
                    | PipelineNode.Stage s when s.Layer.HasValue -> Some(s.Id, s.Layer.Value)
                    | PipelineNode.SubPipeline sub when sub.Layer.HasValue -> Some(sub.Id, sub.Layer.Value)
                    | _ -> None)
                |> fun pairs ->
                    let d = Dictionary<string, LayerId>(StringComparer.OrdinalIgnoreCase)
                    for id, lid in pairs do d[id] <- lid
                    d

            yield!
                p.Edges
                |> Seq.choose (fun e ->
                    match layerByNode.TryGetValue(e.From), layerByNode.TryGetValue(e.To) with
                    | (true, fromLayer), (true, toLayer) when not (fromLayer.Equals(toLayer)) ->
                        match edgeByPair.TryGetValue(struct (toLayer, fromLayer)) with
                        | true, reverseHit when reverseHit.ProjectCount > 0 ->
                            Some(ArchCheckResult(
                                $"pipeline_flow {p.Id}: {e.From} -> {e.To}",
                                Nullable(toLayer),
                                Nullable(fromLayer),
                                false,
                                false,
                                $"FAIL pipeline_flow {p.Id}: reverse dependency {toLayer} -> {fromLayer}",
                                null,
                                reverseHit.Witnesses))
                        | _ -> None
                    | _ -> None)

            for n in p.Nodes do
                match n with
                | PipelineNode.SubPipeline sub -> yield! evaluatePipeline edgeByPair sub
                | PipelineNode.Stage _ -> ()
        }

    let evaluateLayerLanguages (observed: ObservedArchitecture) =
        seq {
            let projects = observed.Projects
            for layer in spec.Layers do
                if not (String.IsNullOrWhiteSpace(layer.Language)) then
                    let expectedLanguage = layer.Language.Trim()
                    let ruleId = $"language {layer.Id} = {expectedLanguage}"
                    let matchedProjects =
                        observed.ProjectGraph.LayersByProject
                        |> Seq.filter (fun kv -> kv.Value.Contains(layer.Id))
                        |> Seq.map (fun kv -> kv.Key)
                        |> Seq.sortBy id
                        |> Seq.toArray

                    if matchedProjects.Length = 0 then
                        yield ArchCheckResult(
                            ruleId,
                            Nullable(layer.Id),
                            Nullable(),
                            true,
                            true,
                            $"Skipped '{ruleId}': layer '{layer.Id}' matched 0 projects.",
                            null,
                            Array.empty)
                    else
                        let violations = ResizeArray<ViolationWitness>()
                        let mutable checkedCount = 0
                        for projName in matchedProjects do
                            match projects.TryGetValue(projName) with
                            | true, info when not (String.IsNullOrWhiteSpace(info.Language)) ->
                                checkedCount <- checkedCount + 1
                                if not (StringComparer.OrdinalIgnoreCase.Equals(info.Language, expectedLanguage)) then
                                    let location =
                                        if not (String.IsNullOrWhiteSpace(info.ProjectPath)) then
                                            $"[Kind:CodeEdit; File:{info.ProjectPath}]"
                                        else
                                            projName
                                    violations.Add(
                                        ViolationWitness(
                                            projName,
                                            $"{info.Language} (expected {expectedLanguage})",
                                            Unchecked.defaultof<RelationSpec>,
                                            location))
                            | _ -> ()

                        if checkedCount = 0 then
                            yield ArchCheckResult(
                                ruleId,
                                Nullable(layer.Id),
                                Nullable(),
                                true,
                                true,
                                $"Skipped '{ruleId}': no language metadata for {matchedProjects.Length} project(s).",
                                null,
                                Array.empty)
                        elif violations.Count > 0 then
                            yield ArchCheckResult(
                                ruleId,
                                Nullable(layer.Id),
                                Nullable(),
                                false,
                                false,
                                $"FAIL {ruleId} ({violations.Count} mismatch(es))",
                                null,
                                violations.ToArray())
                        else
                            yield ArchCheckResult(
                                ruleId,
                                Nullable(layer.Id),
                                Nullable(),
                                true,
                                false,
                                $"PASS {ruleId} ({checkedCount} project(s) checked)",
                                null,
                                Array.empty)
        }

    member _.ClassifyEdge(fromLayer: LayerId, toLayer: LayerId) =
        match indexById.TryGetValue(fromLayer), indexById.TryGetValue(toLayer) with
        | (true, fIdx), (true, tIdx) ->
            let bit = 1UL <<< tIdx
            if ((deniedMask[fIdx] ||| defaultDenyMask[fIdx]) &&& bit) <> 0UL then
                ActualEdgeStatus.Denied
            elif (allowedMask[fIdx] &&& bit) <> 0UL then
                ActualEdgeStatus.Allowed
            else
                ActualEdgeStatus.Undeclared
        | _ -> ActualEdgeStatus.Undeclared

    member this.Evaluate(observed: ObservedArchitecture) =
        this.Evaluate(observed, Nullable())

    member this.Evaluate(observed: ObservedArchitecture, focusEdge: Nullable<ValueTuple<LayerId, LayerId>>) =
        if isNull (box observed) then
            nullArg (nameof observed)

        let results = ResizeArray<ArchCheckResult>()
        if observed.LoadedAssemblyCount = 0 && observed.Warnings.Count > 0 then
            EngineReport(
                observed.EngineName,
                0,
                0,
                [| ArchCheckResult("discover", Nullable(), Nullable(), false, false, observed.Warnings[0].TargetSymbol, null, observed.Warnings) |])
        else
            if observed.Warnings.Count > 0 then
                results.Add(
                    ArchCheckResult(
                        "load-warnings",
                        Nullable(),
                        Nullable(),
                        true,
                        true,
                        $"Skipped {observed.Warnings.Count} unit(s) on load.",
                        null,
                        observed.Warnings))

            results.AddRange(invalidRuleResults)

            let edgeByPair = Dictionary<struct (LayerId * LayerId), ObservedLayerEdge>()
            for e in observed.Edges do
                edgeByPair[struct (e.From, e.To)] <- e

            let scopedRules =
                if focusEdge.HasValue then
                    let struct (fromL, toL) = focusEdge.Value
                    rules |> Seq.filter (fun r -> r.From.Equals(fromL) && r.To.Equals(toL))
                else
                    rules :> seq<EffectiveRule>

            for rule in scopedRules do
                let ruleId = $"{rule.KindLabel} {rule.From} -> {rule.To}"
                let statsOpt =
                    match observed.LayerStats.TryGetValue(rule.From) with
                    | true, s -> Some s
                    | false, _ -> None

                let unitCount =
                    match statsOpt with
                    | Some s -> Math.Max(s.ProjectCount, s.TypeCount)
                    | None -> 0

                if unitCount = 0 then
                    results.Add(
                        ArchCheckResult(
                            ruleId,
                            Nullable(rule.From),
                            Nullable(rule.To),
                            true,
                            true,
                            $"Skipped '{ruleId}': layer '{rule.From}' matched 0 units.",
                            rule.DocComment,
                            Array.empty))
                else
                    match edgeByPair.TryGetValue(struct (rule.From, rule.To)) with
                    | true, hit when hit.ProjectCount > 0 ->
                        results.Add(
                            ArchCheckResult(
                                ruleId,
                                Nullable(rule.From),
                                Nullable(rule.To),
                                false,
                                false,
                                $"FAIL {ruleId} ({hit.ProjectCount} unit(s), {hit.Witnesses.Count} witness(es))",
                                rule.DocComment,
                                hit.Witnesses))
                    | _ ->
                        let s = statsOpt.Value
                        let checkedDesc =
                            if s.ProjectCount > 0 then
                                $"{s.ProjectCount} projects, {s.TypeCount} types checked"
                            else
                                $"{s.TypeCount} types checked"
                        results.Add(
                            ArchCheckResult(
                                ruleId,
                                Nullable(rule.From),
                                Nullable(rule.To),
                                true,
                                false,
                                $"PASS {ruleId} ({checkedDesc})",
                                rule.DocComment,
                                Array.empty))

            if spec.CycleScope <> CycleScope.Disabled && not focusEdge.HasValue then
                results.AddRange(evaluateCycles observed.ProjectGraph)

            if not focusEdge.HasValue && not (isNull observed.Projects) && observed.Projects.Count > 0 then
                results.AddRange(evaluateLayerLanguages observed)

            if not focusEdge.HasValue && spec.Pipelines.Count > 0 then
                spec.Pipelines |> Seq.collect (evaluatePipeline edgeByPair) |> results.AddRange

            if not focusEdge.HasValue && spec.Guards.Count > 0 then
                let findings = if isNull observed.GuardFindings then Array.empty :> IReadOnlyList<ObservedGuardFinding> else observed.GuardFindings
                spec.Guards
                |> Seq.map (fun g ->
                    let matched =
                        findings
                        |> Seq.filter (fun f -> StringComparer.OrdinalIgnoreCase.Equals(f.GuardId, g.Id))
                        |> Seq.map (fun f -> f.Witness)
                        |> Seq.toArray
                    if matched.Length > 0 then
                        ArchCheckResult(g.Id, Nullable(g.Scope), Nullable(), false, false, $"FAIL {g.Id} ({matched.Length})", null, matched)
                    else
                        ArchCheckResult(g.Id, Nullable(g.Scope), Nullable(), true, false, $"PASS {g.Id}", null, Array.empty))
                |> results.AddRange

            let matchesFocus (e: ObservedLayerEdge) =
                if focusEdge.HasValue then
                    let struct (fromL, toL) = focusEdge.Value
                    e.From.Equals(fromL) && e.To.Equals(toL)
                else
                    true

            observed.Edges
            |> Seq.filter (fun e -> e.ProjectCount > 0 && this.ClassifyEdge(e.From, e.To) = ActualEdgeStatus.Undeclared && matchesFocus e)
            |> Seq.map (fun e ->
                let ruleId = $"undeclared {e.From} -> {e.To}"
                match spec.Mode with
                | VerificationMode.Strict ->
                    ArchCheckResult(
                        ruleId,
                        Nullable(e.From),
                        Nullable(e.To),
                        false,
                        false,
                        $"FAIL {ruleId} ({e.ProjectCount} unit(s), {e.Witnesses.Count} witness(es))",
                        null,
                        e.Witnesses)
                | _ ->
                    ArchCheckResult(
                        ruleId,
                        Nullable(e.From),
                        Nullable(e.To),
                        true,
                        true,
                        $"WARN {ruleId} ({e.ProjectCount} unit(s))",
                        null,
                        e.Witnesses))
            |> results.AddRange

            EngineReport(observed.EngineName, observed.LoadedAssemblyCount, observed.LoadedTypeCount, results)

    member this.BuildDeclaredScene() =
        this.BuildDeclaredScene(null, Nullable())

    member this.BuildDeclaredScene(reports: IReadOnlyList<EngineReport> | null) =
        this.BuildDeclaredScene(reports, Nullable())

    member _.BuildDeclaredScene(reports: IReadOnlyList<EngineReport> | null, colorByOverride: Nullable<ColorByAxis>) =
        let failed = HashSet<struct (LayerId * LayerId)>()
        if not (isNull reports) then
            for report in reports do
                for r in report.Results do
                    if not r.Passed && r.From.HasValue && r.To.HasValue then
                        failed.Add(struct (r.From.Value, r.To.Value)) |> ignore

        let axis =
            if colorByOverride.HasValue then colorByOverride.Value
            elif not (isNull spec.Colors) then spec.Colors.By
            else ColorByAxis.Role

        let visibleLayerIds =
            spec.Layers
            |> Seq.filter (fun l -> l.Display)
            |> Seq.map (fun l -> l.Id)
            |> HashSet

        let nodes =
            spec.Layers
            |> Seq.filter (fun l -> l.Display)
            |> Seq.map (fun l -> buildNode l axis)
            |> Seq.toArray
        let edges = ResizeArray<SceneEdge>(spec.AllowRules.Count + failed.Count)
        for allow in spec.AllowRules do
            if visibleLayerIds.Contains(allow.From) && visibleLayerIds.Contains(allow.To) then
                edges.Add(SceneEdge(allow.From, allow.To, ActualEdgeStatus.Allowed, Array.empty))
        for deny in spec.DenyRules do
            if failed.Contains(struct (deny.From, deny.To)) then
                edges.Add(SceneEdge(deny.From, deny.To, ActualEdgeStatus.Denied, Array.empty))

        ArchitectureScene(spec.Name, false, false, nodes, edges)

    member this.BuildActualScene(observed: ObservedArchitecture) =
        this.BuildActualScene(observed, false, Nullable())

    member this.BuildActualScene(observed: ObservedArchitecture, includeAllowed: bool) =
        this.BuildActualScene(observed, includeAllowed, Nullable())

    member this.BuildActualScene(observed: ObservedArchitecture, includeAllowed: bool, colorByOverride: Nullable<ColorByAxis>) =
        if isNull (box observed) then
            nullArg (nameof observed)

        let classified =
            observed.Edges
            |> Seq.map (fun e -> SceneEdge(e.From, e.To, this.ClassifyEdge(e.From, e.To), e.Projects))
            |> Seq.toArray

        let visible =
            if includeAllowed then
                classified
            else
                classified |> Array.filter (fun e -> e.Status <> ActualEdgeStatus.Allowed)

        let visibleLayers: IReadOnlyList<LayerDef> =
            if includeAllowed then
                (spec.Layers |> Seq.filter (fun l -> l.Display) |> Seq.toArray) :> IReadOnlyList<LayerDef>
            else
                let activeIds = HashSet<LayerId>()
                for e in visible do
                    activeIds.Add(e.From) |> ignore
                    activeIds.Add(e.To) |> ignore
                (spec.Layers |> Seq.filter (fun l -> activeIds.Contains(l.Id)) |> Seq.toArray) :> IReadOnlyList<LayerDef>

        let visibleSet =
            visibleLayers |> Seq.map (fun l -> l.Id) |> HashSet
        let visibleEdges =
            if includeAllowed then
                visible |> Array.filter (fun e -> visibleSet.Contains(e.From) && visibleSet.Contains(e.To))
            else
                visible

        let axis =
            if colorByOverride.HasValue then colorByOverride.Value
            elif not (isNull spec.Colors) then spec.Colors.By
            else ColorByAxis.Role

        let nodes = visibleLayers |> Seq.map (fun l -> buildNode l axis) |> Seq.toArray
        ArchitectureScene(spec.Name, true, not includeAllowed, nodes, visibleEdges)

    static member SliceSceneForLayer(scene: ArchitectureScene, focusLayer: LayerId) =
        ArchitecturePolicy.SliceSceneForLayers(scene, [| focusLayer |])

    static member SliceSceneForLayers(scene: ArchitectureScene, focusLayers: IReadOnlyCollection<LayerId>) =
        if isNull (box scene) then nullArg (nameof scene)
        if isNull (box focusLayers) then nullArg (nameof focusLayers)

        if focusLayers.Count = 0 then
            scene
        else
            let focusSet = HashSet<LayerId>(focusLayers)
            let edges =
                scene.Edges
                |> Seq.filter (fun e -> focusSet.Contains(e.From) || focusSet.Contains(e.To))
                |> Seq.toArray

            let activeIds = HashSet<LayerId>(focusSet)
            for e in edges do
                activeIds.Add(e.From) |> ignore
                activeIds.Add(e.To) |> ignore

            let nodes =
                scene.Nodes
                |> Seq.filter (fun n -> activeIds.Contains(n.Id))
                |> Seq.toArray

            if nodes.Length = 0 then
                scene
            else
                let suffix = String.Join("_", focusSet |> Seq.map (fun x -> x.Value))
                ArchitectureScene($"{scene.Title}_{suffix}", scene.IsActual, false, nodes, edges)

    static member BuildLayerSlices(scene: ArchitectureScene) : IReadOnlyList<LayerSceneSlice> =
        if isNull (box scene) then nullArg (nameof scene)

        let slices = ResizeArray<LayerSceneSlice>()
        for node in scene.Nodes do
            if not (node.Group = SceneGroup.External || node.Kind = LayerKind.External || node.Kind = LayerKind.Api) then
                let sliced = ArchitecturePolicy.SliceSceneForLayer(scene, node.Id)
                if sliced.Edges.Count > 0 then
                    slices.Add(LayerSceneSlice(node.Id, sliced))
        slices
