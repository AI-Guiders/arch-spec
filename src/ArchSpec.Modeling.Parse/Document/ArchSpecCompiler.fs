namespace ArchSpec.Modeling.Parse.Document

open System.Collections.Generic
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse
open ArchSpec.Modeling.Parse.Syntax

/// <summary>Compile API result (ADR-0098 front-end).</summary>
[<CLIMutable>]
type ArchSpecCompileResult =
    { Document: DashboardDocument
      Diagnostics: IReadOnlyList<ArchSpecDiagnostic> }

/// <summary>Public compile entry — <see cref="DashboardComposer.parse"/> with diagnostics surface.</summary>
module ArchSpecCompiler =

    let private ruleDiagnostics (text: string) : ArchSpecDiagnostic list =
        ArchSpecRuleChecks.findings (ArchSpecSurfaceSyntax.parse text).Root
        |> List.map (ArchSpecRuleChecks.toDiagnostic text)

    let compile (text: string) (specDirectory: string option) (parseOptions: ArchSpecParseOptions) =
        // Runtime compile must match DashboardComposer.parse (tab archspec merge + completeDocument).
        let document = DashboardComposer.parse text specDirectory parseOptions
        { Document = document
          Diagnostics = ruleDiagnostics text :> IReadOnlyList<_> }

    let compileDefault (text: string) (specDirectory: string option) =
        compile text specDirectory ArchSpecParseOptions.defaultOptions

    /// <summary>Diagnostics for editors and tools. Does not throw on bad input: language rules run on the surface tree, and a parse failure becomes DS009.</summary>
    let diagnose (text: string) (specDirectory: string option) (parseOptions: ArchSpecParseOptions) : ArchSpecDiagnostic list =
        let parseFailure =
            try
                DashboardComposer.parse text specDirectory parseOptions |> ignore
                []
            with :? ArchSpecParseException as ex ->
                let offset = if ex.SourceOffset.HasValue then ex.SourceOffset.Value else 0
                let line, character = ArchSpecRuleChecks.positionOf text offset

                [ ArchSpecDiagnostic.create line character line character ex.Message ex.Severity
                  |> ArchSpecDiagnostic.withCode ex.Code ]

        ruleDiagnostics text @ parseFailure
