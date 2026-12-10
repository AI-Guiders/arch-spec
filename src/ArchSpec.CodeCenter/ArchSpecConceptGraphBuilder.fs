namespace ArchSpec.CodeCenter

open System.Collections.Generic
open AIGuiders.Platform.Modeling.Core.Identity
open ArchSpec.Modeling.Parse.Syntax

module ArchSpecConceptGraphBuilder =

    let private regionEnd (node: ArchSpecAstNode) =
        let mutable endPos = (ArchSpecAst.span node).End

        for child in ArchSpecAst.members node do
            match child with
            | ArchSpecAstNode.EndBlock endBlock -> endPos <- endBlock.Span.End
            | _ -> ()

        endPos

    let private conceptSpan (node: ArchSpecAstNode) =
        let span = ArchSpecAst.span node

        if ArchSpecAst.isOutlineNode node then
            TextSpan.Create span.Start (regionEnd node - span.Start)
        else
            span

    let private addTier (tiers: Map<NodeId, ArchSpecConceptTier>) (edges: ArchSpecConceptEdge list) (parentId: NodeId option) (node: ArchSpecAstNode) =
        if not (ArchSpecAst.isConceptNode node) then
            tiers, edges
        else
            let kind = ArchSpecConceptOntology.kindFromAst node
            let tier =
                { Id = ArchSpecAst.id node
                  Kind = kind
                  Span = conceptSpan node
                  Title = ArchSpecAst.tryTitle node
                  ProjectionRole = ArchSpecConceptOntology.projectionRole kind }

            let tiers = tiers |> Map.add tier.Id tier

            let edges =
                match parentId with
                | None -> edges
                | Some parent ->
                    { ParentId = parent
                      ChildId = tier.Id
                      Kind = ArchSpecConceptEdgeKind.Contains }
                    :: edges

            tiers, edges

    let build (tree: ParseTree) : ArchSpecConceptGraph =
        let tiers = Map.empty
        let edges = []
        let rootId = ArchSpecAst.id tree.Root

        let rec walk (parentId: NodeId option) (tiers, edges) (node: ArchSpecAstNode) =
            let tiers, edges = addTier tiers edges parentId node
            let parentForChildren =
                if ArchSpecAst.isConceptNode node then Some(ArchSpecAst.id node)
                else parentId

            let tiers, edges =
                ArchSpecAst.members node
                |> Array.fold (fun state child ->
                    if ArchSpecAst.isEndBlock child then state
                    else walk parentForChildren state child) (tiers, edges)

            tiers, edges

        let tiers, edges = walk None (tiers, edges) tree.Root

        { Tree = tree
          RootId = rootId
          Tiers = tiers
          Edges = edges }

    let buildFromText (text: string) =
        build (ArchSpecSurfaceSyntax.parse text)

    /// Deepest outline tier containing <paramref name="offset" /> (prefer over raw AST walk for diagnostics).
    let findTierAt (graph: ArchSpecConceptGraph) (offset: int) =
        graph.Tiers
        |> Map.toList
        |> List.choose (fun (_, tier) ->
            if tier.Span.Start <= offset && offset < tier.Span.End then Some tier else None)
        |> List.sortBy (fun tier -> tier.Span.Length)
        |> List.tryLast
