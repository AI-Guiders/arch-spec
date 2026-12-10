namespace ArchSpec.CodeCenter

open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Syntax

/// <summary>CodeCenter view of language rules: codes and severities come from ArchSpec.Modeling.Core.</summary>
module ArchSpecDiagnosticCatalog =

    let private severityText (rule: ArchSpecRule) =
        match ArchSpecRules.severity rule with
        | ArchSpecDiagnosticSeverity.Warning -> "warning"
        | _ -> "error"

    let ofRule (rule: ArchSpecRule) (span: TextSpan) (message: string) : ProfileLawDiagnostic =
        { Code = ArchSpecRules.code rule
          Message = message
          Start = span.Start
          Length = max 1 span.Length
          Severity = severityText rule }

    let ofFinding (finding: ArchSpecRuleFinding) : ProfileLawDiagnostic =
        ofRule finding.Rule finding.Span finding.Message
