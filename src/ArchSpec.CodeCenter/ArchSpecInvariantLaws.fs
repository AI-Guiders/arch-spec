namespace ArchSpec.CodeCenter

open ArchSpec.Modeling.Core

/// ADR-0067 InvariantLaws entry point — delegates to graph rule engine.
module ArchSpecInvariantLaws =

    let all = ArchSpecRuleEngine.evaluate

    let outlineSpansAreValid (graph: ArchSpecConceptGraph) =
        ArchSpecRuleEngine.evaluate graph
        |> List.filter (fun diagnostic -> diagnostic.Code = ArchSpecRules.code ArchSpecRule.EmptyOutlineSpan)

    let cardReferencesUnderCards (graph: ArchSpecConceptGraph) =
        ArchSpecRuleEngine.evaluate graph
        |> List.filter (fun diagnostic -> diagnostic.Code = ArchSpecRules.code ArchSpecRule.CardReferenceOutsideCards)
