namespace ArchSpec.CodeCenter

open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Syntax

/// <summary>CodeCenter rule evaluation: language rules come from ArchSpec; graph-only rules stay here.</summary>
module ArchSpecRuleEngine =

    let rec private outlineNodes (node: ArchSpecAstNode) : ArchSpecAstNode list =
        [ if ArchSpecAst.isOutlineNode node then
              yield node

          for child in ArchSpecAst.members node do
              yield! outlineNodes child ]

    /// Predicate: concept outline span is empty in the built graph.
    let private emptyOutlineFindings (graph: ArchSpecConceptGraph) : ArchSpecRuleFinding list =
        outlineNodes graph.Tree.Root
        |> List.choose (fun node ->
            match Map.tryFind (ArchSpecAst.id node) graph.Tiers with
            | Some concept when concept.Span.End <= concept.Span.Start ->
                let finding: ArchSpecRuleFinding =
                    { Rule = ArchSpecRule.EmptyOutlineSpan
                      Message = $"outline node '{ArchSpecConceptOntology.outlineCaption concept.Kind}' has empty span"
                      Span = concept.Span }

                Some finding
            | _ -> None)

    let evaluateFindings (graph: ArchSpecConceptGraph) : ArchSpecRuleFinding list =
        ArchSpecRuleChecks.findings graph.Tree.Root @ emptyOutlineFindings graph

    let evaluate (graph: ArchSpecConceptGraph) : ProfileLawDiagnostic list =
        evaluateFindings graph |> List.map ArchSpecDiagnosticCatalog.ofFinding
