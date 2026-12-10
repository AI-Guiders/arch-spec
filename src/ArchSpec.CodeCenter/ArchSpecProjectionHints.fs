namespace ArchSpec.CodeCenter

open System
open AIGuiders.Platform.Modeling.CodeCenter
open AIGuiders.Platform.Modeling.Core.Identity

/// Planet projection visitors over AST tiers (ADR-0067 ProjectionHints).
module ArchSpecProjectionHints =

    let availableProjections () : ProjectionDescriptor list =
        List.append
            (ProjectionDescriptor.defaultAvailable ())
            [ { Kind = DocumentProjectionKind.Diagram
                PluginId = "archspec.diagram"
                NodeId = None
                Dialect = None }
              { Kind = DocumentProjectionKind.Form
                PluginId = "archspec.form"
                NodeId = None
                Dialect = None }
              { Kind = DocumentProjectionKind.Preview
                PluginId = "archspec.preview"
                NodeId = None
                Dialect = None } ]

    let tiersByRole (graph: ArchSpecConceptGraph) (role: ArchSpecProjectionRole) =
        graph.Tiers
        |> Map.toList
        |> List.choose (fun (_, tier) ->
            if tier.ProjectionRole = role then Some tier else None)
        |> List.sortBy (fun tier -> tier.Span.Start)

    let diagramTiers graph = tiersByRole graph ArchSpecProjectionRole.Diagram

    let formFieldTiers graph = tiersByRole graph ArchSpecProjectionRole.FormField

    let formatPreviewLabel (tier: ArchSpecConceptTier) =
        let role =
            match tier.ProjectionRole with
            | ArchSpecProjectionRole.Diagram -> "diagram"
            | ArchSpecProjectionRole.FormField -> "form"
            | ArchSpecProjectionRole.Outline -> "outline"

        $"[{role}] {ArchSpecConceptOntology.treeCaption tier}"

    type OutlineTierRow =
        { Tier: ArchSpecConceptTier
          Caption: string
          KindKeyword: string
          Identifier: string option
          Depth: int }

    let outlineRows (graph: ArchSpecConceptGraph) : OutlineTierRow[] =
        let parents =
            graph.Edges
            |> List.groupBy (fun edge -> edge.ChildId)
            |> List.map (fun (child, edges) -> child, edges |> List.map (fun edge -> edge.ParentId))
            |> Map.ofList

        let rec depth nodeId =
            match Map.tryFind nodeId parents with
            | None -> 0
            | Some parentIds ->
                parentIds |> List.map (fun parentId -> depth parentId + 1) |> List.max

        graph.Tiers
        |> Map.toList
        |> List.choose (fun (_, tier) ->
            match tier.Kind with
            | ArchSpecConceptKind.CompilationUnit -> None
            | _ ->
                Some
                    { Tier = tier
                      Caption = ArchSpecConceptOntology.treeCaption tier
                      KindKeyword = ArchSpecConceptOntology.kindKeyword tier.Kind
                      Identifier = ArchSpecConceptOntology.tryIdentifier tier.Kind
                      Depth = max 0 (depth tier.Id - 1) })
        |> List.sortBy (fun row -> row.Tier.Span.Start)
        |> Array.ofList

    type OutlineTreeNode =
        { Tier: ArchSpecConceptTier
          Caption: string
          KindKeyword: string
          Identifier: string option
          Depth: int
          Children: OutlineTreeNode[] }

    let outlineTree (graph: ArchSpecConceptGraph) : OutlineTreeNode[] =
        let hasParent =
            graph.Edges
            |> List.map (fun e -> e.ChildId)
            |> Set.ofList

        let childrenByParent =
            graph.Edges
            |> List.groupBy (fun edge -> edge.ParentId)
            |> List.map (fun (parentId, edges) ->
                let sortedChildren =
                    edges
                    |> List.choose (fun e -> Map.tryFind e.ChildId graph.Tiers)
                    |> List.sortBy (fun t -> t.Span.Start)
                parentId, sortedChildren)
            |> Map.ofList

        let rec buildNode (depth: int) (tier: ArchSpecConceptTier) : OutlineTreeNode =
            let childTiers =
                Map.tryFind tier.Id childrenByParent
                |> Option.defaultValue []
            { Tier = tier
              Caption = ArchSpecConceptOntology.treeCaption tier
              KindKeyword = ArchSpecConceptOntology.kindKeyword tier.Kind
              Identifier = ArchSpecConceptOntology.tryIdentifier tier.Kind
              Depth = depth
              Children = childTiers |> List.map (buildNode (depth + 1)) |> Array.ofList }

        let rootTiers =
            graph.Tiers
            |> Map.toList
            |> List.choose (fun (_, tier) ->
                if not (Set.contains tier.Id hasParent) then Some tier else None)
            |> List.sortBy (fun t -> t.Span.Start)

        rootTiers
        |> List.collect (fun topTier ->
            match topTier.Kind with
            | ArchSpecConceptKind.CompilationUnit ->
                Map.tryFind topTier.Id childrenByParent |> Option.defaultValue []
            | _ -> [ topTier ])
        |> List.map (buildNode 0)
        |> Array.ofList

    let buildPreviewOutline (graph: ArchSpecConceptGraph) =
        let depthById =
            let parents =
                graph.Edges
                |> List.groupBy (fun edge -> edge.ChildId)
                |> List.map (fun (child, edges) -> child, edges |> List.map (fun edge -> edge.ParentId))
                |> Map.ofList

            let rec depth nodeId =
                match Map.tryFind nodeId parents with
                | None -> 0
                | Some parentIds ->
                    parentIds |> List.map (fun parentId -> depth parentId + 1) |> List.max

            graph.Tiers |> Map.map (fun _ tier -> depth tier.Id)

        graph.Tiers
        |> Map.toList
        |> List.sortBy (fun (_, tier) -> tier.Span.Start)
        |> List.map (fun (_, tier) ->
            let indent = depthById.[tier.Id]
            $"{String(' ', indent * 2)}{formatPreviewLabel tier}")
        |> String.concat Environment.NewLine

module ArchSpecProjectionBridge =

    let buildConceptGraph (text: string) = ArchSpecConceptGraphBuilder.buildFromText text

    let diagramNodeIds (graph: ArchSpecConceptGraph) =
        ArchSpecProjectionHints.diagramTiers graph |> List.map (fun tier -> tier.Id)

    let formFieldNodeIds (graph: ArchSpecConceptGraph) =
        ArchSpecProjectionHints.formFieldTiers graph |> List.map (fun tier -> tier.Id)

    let containsDiagramNode (graph: ArchSpecConceptGraph) (nodeId: NodeId) =
        diagramNodeIds graph |> List.exists (fun id -> id = nodeId)

    let containsFormFieldNode (graph: ArchSpecConceptGraph) (nodeId: NodeId) =
        formFieldNodeIds graph |> List.exists (fun id -> id = nodeId)

    let buildPreviewOutlineFromText (text: string) =
        let graph = ArchSpecConceptGraphBuilder.buildFromText text
        ArchSpecProjectionHints.buildPreviewOutline graph
