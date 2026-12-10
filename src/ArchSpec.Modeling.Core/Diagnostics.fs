namespace ArchSpec.Modeling.Core

/// <summary>Declare-time diagnostic severity (F# SSOT per ADR-0048).</summary>
type ArchSpecDiagnosticSeverity =
    | Error
    | Warning
    | Information

/// <summary>Zero-based source span for archspec fragments.</summary>
[<CLIMutable>]
type SourceSpan =
    { Line: int
      Character: int
      EndLine: int
      EndCharacter: int }

/// <summary>Accumulated parse/validation diagnostic. Code is the stable DS### rule code when a language rule produced it.</summary>
[<CLIMutable>]
type ArchSpecDiagnostic =
    { Span: SourceSpan
      Message: string
      Severity: ArchSpecDiagnosticSeverity
      Code: string option }

module ArchSpecDiagnostic =
    let create line character endLine endCharacter message severity =
        { Span =
            { Line = line
              Character = character
              EndLine = endLine
              EndCharacter = endCharacter }
          Message = message
          Severity = severity
          Code = None }

    let withCode (code: string) (diagnostic: ArchSpecDiagnostic) =
        { diagnostic with Code = Some code }

    let error line character endLine endCharacter message =
        create line character endLine endCharacter message ArchSpecDiagnosticSeverity.Error
