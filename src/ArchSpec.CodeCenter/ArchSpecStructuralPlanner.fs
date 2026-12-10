namespace ArchSpec.CodeCenter

open System
open AIGuiders.Platform.Modeling.CodeCenter
open AIGuiders.Platform.Modeling.Core.Identity
open ArchSpec.Modeling.Parse.Syntax

/// AST-first structural edits: mutate text at tier-aware offsets, then rebuild AST + tiers.
module ArchSpecStructuralPlanner =

    let private lineIndent (text: string) (offset: int) =
        let lineStart =
            if offset <= 0 then
                0
            else
                text.LastIndexOf('\n', offset - 1) + 1

        let mutable column = lineStart

        while column < text.Length && text.[column] = ' ' do
            column <- column + 1

        text.Substring(lineStart, column - lineStart)

    let private findAstNode (root: ArchSpecAstNode) (nodeId: NodeId) =
        let rec walk (node: ArchSpecAstNode) =
            if ArchSpecAst.id node = nodeId then
                Some node
            else
                ArchSpecAst.members node |> Array.tryPick walk

        walk root

    let private isContainer (tier: ArchSpecConceptTier) =
        match tier.Kind with
        | ArchSpecConceptKind.DashboardModule _
        | ArchSpecConceptKind.TabModule _
        | ArchSpecConceptKind.UnitModule _
        | ArchSpecConceptKind.Block _ -> true
        | _ -> false

    let private expectedEndKeyword (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.ModuleDeclaration n ->
            match n.Directive with
            | ArchSpecModuleDirective.Dashboard _ -> Some(ArchSpecBlockKeyword.Other "dashboard")
            | ArchSpecModuleDirective.Tab _ -> Some ArchSpecBlockKeyword.Tab
            | ArchSpecModuleDirective.Module(kind, _) ->
                let keyword = ArchSpecModuleKind.toKeyword kind
                ArchSpecBlockKeyword.tryOfName keyword
                |> Option.defaultWith (fun () -> ArchSpecBlockKeyword.Other keyword)
                |> Some
        | ArchSpecAstNode.BlockDeclaration n ->
            match n.Opener with
            | ArchSpecBlockOpener.Named(keyword, _) -> Some keyword
            | ArchSpecBlockOpener.Anonymous keyword -> Some keyword
        | _ -> None

    let private closingEndOffset (node: ArchSpecAstNode) =
        match expectedEndKeyword node with
        | None -> None
        | Some keyword ->
            ArchSpecAst.descendants node
            |> Seq.tryFind (function
                | ArchSpecAstNode.EndBlock n when n.EndKeyword = keyword -> true
                | _ -> false)
            |> Option.map (fun endNode -> (ArchSpecAst.span endNode).Start)

    let private memberLineIndent (text: string) (ast: ArchSpecAstNode) =
        let members =
            ArchSpecAst.members ast
            |> Array.filter (fun child -> not (ArchSpecAst.isEndBlock child))

        match members |> Array.tryLast with
        | Some lastChild -> lineIndent text (ArchSpecAst.span lastChild).Start
        | None ->
            let headerIndent = lineIndent text (ArchSpecAst.span ast).Start
            headerIndent + "    "

    let private insertionOffset (graph: ArchSpecConceptGraph) (anchorId: NodeId) =
        match Map.tryFind anchorId graph.Tiers, findAstNode graph.Tree.Root anchorId with
        | None, _ -> Error $"anchor {anchorId} not found in concept tiers"
        | Some tier, None -> Error $"anchor {anchorId} not found in AST"
        | Some tier, Some ast ->
            let text = graph.Tree.Text

            let offset, indent =
                if isContainer tier then
                    let offset = closingEndOffset ast |> Option.defaultValue tier.Span.End
                    offset, memberLineIndent text ast
                else
                    tier.Span.End, lineIndent text tier.Span.Start

            Ok(offset, indent)

    let private insertSourceLine (text: string) (offset: int) (indent: string) (sourceLine: string) =
        let trimmed = sourceLine.Trim()
        let block = Environment.NewLine + indent + trimmed + Environment.NewLine
        text.Insert(offset, block)

    let private rebuildSnapshot (text: string) =
        let snapshot, _, _ = ArchSpecProfileRebuild.rebuild text
        snapshot

    let private planInsertBlock (before: DocumentSnapshot) (anchorId: NodeId) (sourceLine: string) =
        let graph, _ = ArchSpecSerializeRules.parseAndBuild before.Text

        match insertionOffset graph anchorId with
        | Error message -> Error message
        | Ok(offset, indent) ->
            let newText = insertSourceLine before.Text offset indent sourceLine
            let after = rebuildSnapshot newText

            let inserted =
                after.Nodes
                |> Map.toList
                |> List.tryFind (fun (id, _) -> not (Map.containsKey id before.Nodes))

            match inserted with
            | Some(nodeId, _) ->
                Ok
                    { Snapshot = after
                      Inverse = Some(RemoveBlock nodeId)
                      InverseQuality = InverseQuality.Exact }
            | None -> Error "insert block did not create a node"

    let private planRenameMember (before: DocumentSnapshot) (nodeId: NodeId) (newName: string) =
        match DocumentGraph.renameNode before nodeId newName with
        | Error message -> Error message
        | Ok renamed ->
            let snapshot = rebuildSnapshot renamed.Text
            let inverse =
                Map.tryFind nodeId before.Nodes
                |> Option.map (fun node -> RenameMember(nodeId, node.Name))

            Ok
                { Snapshot = snapshot
                  Inverse = inverse
                  InverseQuality = InverseQuality.Exact }

    let plan (before: DocumentSnapshot) (edit: StructuralEdit) : Result<StructuralPlanOutcome, string> =
        match edit with
        | InsertBlock(anchorId, sourceLine) -> planInsertBlock before anchorId sourceLine
        | RenameMember(nodeId, newName) -> planRenameMember before nodeId newName
        | other ->
            match StructuralPlanGraph.plan before other with
            | Error message -> Error message
            | Ok outcome -> Ok { outcome with Snapshot = rebuildSnapshot outcome.Snapshot.Text }
