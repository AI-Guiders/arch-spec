namespace ArchSpec.CodeCenter

open AIGuiders.Platform.Modeling.Core.Identity
open ArchSpec.Modeling.Parse.Formatting
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Syntax

/// Text serialization policy for ArchSpec block surface (ADR-0067 SerializeRules).
module ArchSpecSerializeRules =

    let defaultFormatOptions = ArchSpecFormatOptions.defaultOptions

    /// Preserve source text (parse does not rewrite); used for structural round-trip checks.
    let serializePreserve (graph: ArchSpecConceptGraph) = graph.Tree.Text

    /// Canonical layout projection respecting block indent laws.
    let serializeFormat (graph: ArchSpecConceptGraph) =
        ArchSpecBlockFormatter.format graph.Tree.Text defaultFormatOptions

    let parseAndBuild (text: string) =
        let tree = ArchSpecSurfaceSyntax.parse text
        let graph = ArchSpecConceptGraphBuilder.build tree
        graph, ArchSpecInvariantLaws.all graph

    /// Structural round-trip: parse → concept graph → preserve serialize → parse yields equivalent outline.
    let roundTripOutline (text: string) =
        let graph, laws = parseAndBuild text

        if not (List.isEmpty laws) then
            Result.Error laws
        else
            let reparsed = parseAndBuild (serializePreserve graph)

            let outlineSignature (g: ArchSpecConceptGraph) =
                g.Tiers
                |> Map.toList
                |> List.sortBy (fun (_, tier) -> tier.Span.Start)
                |> List.map (fun (_, tier) ->
                    let id = NumericId.value (NodeId.carrier tier.Id)
                    $"{id}:{ArchSpecConceptOntology.outlineCaption tier.Kind}:{tier.ProjectionRole}")

            if outlineSignature graph = outlineSignature (fst reparsed) then
                Ok graph
            else
                Result.Error
                    [ ArchSpecDiagnosticCatalog.ofRule
                          ArchSpecRule.RoundTripOutlineChanged
                          (TextSpan.Create 0 1) "outline signature changed after preserve serialize round-trip" ]
