namespace ArchSpec.Modeling.Core.Tests

open ArchSpec.Modeling.Core

/// <summary>Test-only bridge to transitional C# diagnostics (ADR-0048 §7).</summary>
module DiagnosticInterop =
    type LegacyDiagnostic = ArchSpec.Compiler.Contract.ArchSpecDiagnostic
    type LegacySeverity = ArchSpec.Compiler.Contract.ArchSpecDiagnosticSeverity

    let private toLegacySeverity =
        function
        | ArchSpecDiagnosticSeverity.Error -> LegacySeverity.Error
        | ArchSpecDiagnosticSeverity.Warning -> LegacySeverity.Warning
        | ArchSpecDiagnosticSeverity.Information -> LegacySeverity.Information

    let private fromLegacySeverity (severity: LegacySeverity) =
        match severity with
        | LegacySeverity.Error -> ArchSpecDiagnosticSeverity.Error
        | LegacySeverity.Warning -> ArchSpecDiagnosticSeverity.Warning
        | LegacySeverity.Information -> ArchSpecDiagnosticSeverity.Information
        | _ -> ArchSpecDiagnosticSeverity.Error

    let toLegacy (diagnostic: ArchSpecDiagnostic) : LegacyDiagnostic =
        LegacyDiagnostic(
            diagnostic.Span.Line,
            diagnostic.Span.Character,
            diagnostic.Span.EndLine,
            diagnostic.Span.EndCharacter,
            diagnostic.Message,
            toLegacySeverity diagnostic.Severity)

    let fromLegacy (diagnostic: LegacyDiagnostic) : ArchSpecDiagnostic =
        { Span =
            { Line = diagnostic.Line
              Character = diagnostic.Character
              EndLine = diagnostic.EndLine
              EndCharacter = diagnostic.EndCharacter }
          Message = diagnostic.Message
          Severity = fromLegacySeverity diagnostic.Severity
          Code = None }
