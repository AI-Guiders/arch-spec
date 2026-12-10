namespace ArchSpec.CodeCenter

open AIGuiders.Platform.Modeling.CodeCenter
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Diagram
open ArchSpec.Modeling.Parse.Syntax

/// CodeCenter completion provider backed directly by <see cref="ArchSpecGrammarGraph"/> (ARCHSPEC-ADR-0134).
module ArchSpecCompletion =

    let private mapExpectation (exp: ArchSpecGrammarGraph.GrammarExpectation) : CompletionItem list =
        match exp with
        | ArchSpecGrammarGraph.GrammarExpectation.Keyword(word, _) ->
            [ { Label = word; Kind = "keyword"; Edit = None } ]
        | ArchSpecGrammarGraph.GrammarExpectation.PropertyKey(spec, _) ->
            [ { Label = spec.Name; Kind = "property"; Edit = None } ]
        | ArchSpecGrammarGraph.GrammarExpectation.ClosingKeyword word ->
            [ { Label = "end"; Kind = "keyword"; Edit = None }
              { Label = word; Kind = "keyword"; Edit = None } ]
        | ArchSpecGrammarGraph.GrammarExpectation.UnitKindKeyword ->
            ImportKindRegistry.unitManifest
            |> Array.map (fun e -> { Label = e.UnitKeyword; Kind = "keyword"; Edit = None })
            |> Array.toList
        | ArchSpecGrammarGraph.GrammarExpectation.ImportKindKeyword ->
            ImportKindRegistry.allDefinitions
            |> Array.map (fun d -> { Label = d.Keyword; Kind = "keyword"; Edit = None })
            |> Array.toList
        | ArchSpecGrammarGraph.GrammarExpectation.TransformPluginId ->
            TransformDeclarations.registered ()
            |> List.map (fun t -> { Label = t.Id; Kind = "transform"; Edit = None })
        | ArchSpecGrammarGraph.GrammarExpectation.DiagramKindId ->
            DiagramKindRegistry.knownKinds ()
            |> List.map (fun k -> { Label = k; Kind = "diagram"; Edit = None })
        | ArchSpecGrammarGraph.GrammarExpectation.ValueDomain(_, values) ->
            values |> List.map (fun v -> { Label = v; Kind = "literal"; Edit = None })
        | ArchSpecGrammarGraph.GrammarExpectation.SymbolRef _ ->
            []

    let getCompletions (snapshot: DocumentSnapshot) (anchor: SessionAnchor) : CompletionItem list =
        let tree = SyntaxTree.parse snapshot.Text
        let query = ArchSpecGrammarGraph.expectedAt tree anchor.Offset
        query.Expectations
        |> List.collect mapExpectation
        |> List.filter (fun item ->
            System.String.IsNullOrEmpty query.Prefix
            || item.Label.StartsWith(query.Prefix, System.StringComparison.OrdinalIgnoreCase))

    let getStructuralCompletions (snapshot: DocumentSnapshot) (anchor: SessionAnchor) : StructuralCompletionItem list =
        match DocumentGraph.findNodeAt snapshot anchor.Offset with
        | None -> []
        | Some node ->
            let tree = SyntaxTree.parse snapshot.Text
            let query = ArchSpecGrammarGraph.expectedAt tree anchor.Offset
            query.Expectations
            |> List.choose (function
                | ArchSpecGrammarGraph.GrammarExpectation.Keyword(word, detail) ->
                    Some
                        { Label = word
                          Description = detail
                          Edit = InsertBlock(node.Id, word) }
                | _ -> None)
