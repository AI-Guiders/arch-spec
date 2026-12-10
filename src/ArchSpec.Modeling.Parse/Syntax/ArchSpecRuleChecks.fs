namespace ArchSpec.Modeling.Parse.Syntax

open System
open System.Collections.Generic
open ArchSpec.Modeling.Core

/// <summary>One language rule violation found on the surface tree.</summary>
type ArchSpecRuleFinding =
    { Rule: ArchSpecRule
      Message: string
      Span: TextSpan }

    member this.Descriptor = ArchSpecRules.descriptor this.Rule
    member this.Code = this.Descriptor.Code
    member this.Severity = this.Descriptor.Severity
    member this.ToException() = this.Descriptor.CreateException(this.Message, Some this.Span.Start)

/// <summary>Language rules evaluated in one document-order pass over the surface tree (ADR-0102).</summary>
module ArchSpecRuleChecks =

    type private BlockFrame =
        { Keyword: ArchSpecBlockKeyword
          Identifier: string option
          Span: TextSpan }

    let private moduleFrame (directive: ArchSpecModuleDirective) (span: TextSpan) : BlockFrame =
        match directive with
        | ArchSpecModuleDirective.Dashboard id ->
            { Keyword = ArchSpecBlockKeyword.Other "dashboard"
              Identifier = Some id
              Span = span }
        | ArchSpecModuleDirective.Tab id ->
            { Keyword = ArchSpecBlockKeyword.Tab
              Identifier = Some id
              Span = span }
        | ArchSpecModuleDirective.Module(kind, id) ->
            let keyword = ArchSpecModuleKind.toKeyword kind
            let kw =
                ArchSpecBlockKeyword.tryOfName keyword
                |> Option.defaultWith (fun () -> ArchSpecBlockKeyword.Other keyword)
            { Keyword = kw
              Identifier = Some id
              Span = span }

    let private moduleParticipatesInBlockBalance (node: ArchSpecAstNode) (directive: ArchSpecModuleDirective) =
        let frame = moduleFrame directive (ArchSpecAst.span node)
        ArchSpecAst.members node
        |> Array.exists (function
            | ArchSpecAstNode.EndBlock n -> n.EndKeyword = frame.Keyword
            | _ -> false)

    let private blockFrame (opener: ArchSpecBlockOpener) (span: TextSpan) : BlockFrame =
        match opener with
        | ArchSpecBlockOpener.Named(keyword, identifier) ->
            { Keyword = keyword
              Identifier = Some identifier
              Span = span }
        | ArchSpecBlockOpener.Anonymous keyword ->
            { Keyword = keyword
              Identifier = None
              Span = span }

    /// Tab blocks without a matching `end tab` in their subtree are registry headers, not balance frames.
    /// Brace-delimited blocks (`{ … }`) and bodyless composite sources (`source s = UnionAll(a, b)`)
    /// do not close with `end <keyword>`.
    let private participatesInBlockBalance (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.BlockDeclaration n ->
            let hasBraceOnHeader =
                n.Tokens
                |> Array.exists (fun t -> t.LexKind = ArchSpec.Modeling.Parse.Lexing.TokenKind.LBrace)

            let isBodylessOrigin =
                n.Origin.IsSome && n.Members.Length = 0

            if hasBraceOnHeader || isBodylessOrigin then
                false
            else
                match n.Opener with
                | ArchSpecBlockOpener.Named(ArchSpecBlockKeyword.Tab, id) ->
                    ArchSpecAst.hasClosingEndBlock node ArchSpecBlockKeyword.Tab (Some id)
                | _ -> true
        | _ -> true

    let private opensCards (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.BlockDeclaration n ->
            match n.Opener with
            | ArchSpecBlockOpener.Named(ArchSpecBlockKeyword.Cards, _) -> true
            | ArchSpecBlockOpener.Anonymous ArchSpecBlockKeyword.Cards -> true
            | _ -> false
        | _ -> false

    /// <summary>Zero-based line and character for a source offset.</summary>
    let positionOf (text: string) (offset: int) : int * int =
        let limit = min (max offset 0) text.Length
        let mutable line = 0
        let mutable lineStart = 0

        for i in 0 .. limit - 1 do
            if text.[i] = '\n' then
                line <- line + 1
                lineStart <- i + 1

        line, limit - lineStart

    let findings (root: ArchSpecAstNode) : ArchSpecRuleFinding list =
        let violations = ResizeArray<ArchSpecRuleFinding>()
        let blockStack = Stack<BlockFrame>()
        let cardsDepth = ref 0

        let signal (rule: ArchSpecRule) (message: string) (span: TextSpan) =
            let finding: ArchSpecRuleFinding =
                { Rule = rule
                  Message = message
                  Span = span }

            violations.Add finding

        let rec walk (node: ArchSpecAstNode) =
            match node with
            | ArchSpecAstNode.CardReference n when cardsDepth.Value = 0 ->
                signal ArchSpecRule.CardReferenceOutsideCards $"card reference '{n.CardId}' is not nested under a cards block" n.Span
            | ArchSpecAstNode.ModuleDeclaration n ->
                if moduleParticipatesInBlockBalance node n.Directive then
                    blockStack.Push(moduleFrame n.Directive n.Span)
                let mutable seenCode = false

                for child in ArchSpecAst.members node do
                    match child with
                    | ArchSpecAstNode.ImportDeclaration import when seenCode ->
                        signal ArchSpecRule.ImportAfterCode $"'{import.Keyword}' belongs in the module header, before code sections." import.Span
                    | ArchSpecAstNode.BlockDeclaration b when
                        (match b.Opener with
                         | ArchSpecBlockOpener.Named(ArchSpecBlockKeyword.Other kw, _)
                         | ArchSpecBlockOpener.Anonymous(ArchSpecBlockKeyword.Other kw) ->
                             String.Equals(kw, "import", StringComparison.OrdinalIgnoreCase)
                         | _ -> false) ->
                        if seenCode then
                            signal ArchSpecRule.ImportAfterCode "'import' belongs in the module header, before code sections." b.Span
                    | ArchSpecAstNode.ImportDeclaration _
                    | ArchSpecAstNode.ClauseDeclaration { Kind = ClauseKind.NamespaceClause _ }
                    | ArchSpecAstNode.BlankLine _ -> ()
                    | _ when ArchSpecAst.isTrivia child -> ()
                    | _ -> seenCode <- true

                    walk child
            | ArchSpecAstNode.BlockDeclaration n ->
                if participatesInBlockBalance node then
                    blockStack.Push(blockFrame n.Opener n.Span)

                let cards = opensCards node

                if cards then
                    cardsDepth.Value <- cardsDepth.Value + 1

                for child in ArchSpecAst.members node do
                    walk child

                if cards then
                    cardsDepth.Value <- cardsDepth.Value - 1
            | ArchSpecAstNode.EndBlock n when n.EndKeyword = ArchSpecBlockKeyword.Other "}" ->
                ()
            | ArchSpecAstNode.EndBlock n ->
                if blockStack.Count = 0 then
                    signal ArchSpecRule.ExtraEndBlock "unexpected end block" n.Span
                else
                    let frame = blockStack.Pop()

                    if frame.Keyword <> n.EndKeyword then
                        signal
                            ArchSpecRule.MismatchedEndKeyword
                            $"end {ArchSpecBlockKeyword.toEndName n.EndKeyword} does not match opener {ArchSpecBlockKeyword.toEndName frame.Keyword}"
                            n.Span

                    match frame.Identifier, n.EndId with
                    | Some openerId, Some endId when not (String.Equals(openerId, endId, StringComparison.Ordinal)) ->
                        signal ArchSpecRule.MismatchedEndIdentifier $"end block identifier '{endId}' does not match opener '{openerId}'" n.Span
                    | _ -> ()
            | _ ->
                for child in ArchSpecAst.members node do
                    walk child

        walk root

        if blockStack.Count > 0 then
            let frame = blockStack.Peek()
            signal ArchSpecRule.UnclosedBlock $"unclosed block '{ArchSpecBlockKeyword.toEndName frame.Keyword}'" frame.Span

        List.ofSeq violations

    let private customCheckers = System.Collections.Concurrent.ConcurrentDictionary<string, ArchSpecAstNode -> ArchSpecRuleFinding list>(StringComparer.OrdinalIgnoreCase)

    /// Register a pluggable AST rule checker by id.
    let registerChecker (checkerId: string) (checker: ArchSpecAstNode -> ArchSpecRuleFinding list) =
        customCheckers.[checkerId] <- checker

    /// Evaluate all active built-in and plugin AST rule checkers against the syntax tree.
    let evaluateAll (root: ArchSpecAstNode) : ArchSpecRuleFinding list =
        let baseFindings =
            findings root
            |> List.filter (fun f -> ArchSpecRules.isCheckerEnabled(f.Descriptor.Id))

        let pluginFindings =
            [ for kv in customCheckers do
                if ArchSpecRules.isCheckerEnabled kv.Key then
                    yield! kv.Value root ]

        baseFindings @ pluginFindings

    let toDiagnostic (text: string) (finding: ArchSpecRuleFinding) : ArchSpecDiagnostic =
        let line, character = positionOf text finding.Span.Start
        let endLine, endCharacter = positionOf text finding.Span.End

        ArchSpecDiagnostic.create line character endLine endCharacter finding.Message finding.Severity
        |> ArchSpecDiagnostic.withCode finding.Code

    /// Convert a caught <see cref="ArchSpecParseException"/> into a <see cref="ArchSpecRuleFinding"/> with its owning rule descriptor.
    let fromException (ex: ArchSpecParseException) : ArchSpecRuleFinding =
        let start = if ex.SourceOffset.HasValue then ex.SourceOffset.Value else 0
        { Rule = ex.Rule
          Message = ex.Message
          Span = TextSpan.Create start (start + 1) }
