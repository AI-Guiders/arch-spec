namespace ArchSpec.Modeling.Parse.Formatting

open System
open System.Collections.Generic
open ArchSpec.Modeling.Parse.Lexing
open ArchSpec.Modeling.Parse.Syntax

/// <summary>
/// AST-based formatter over <see cref="ArchSpecAstNode"/> (ADR-0130 / ADR-0139):
/// walks the parsed syntax tree (`ArchSpecSurfaceSyntax.parse`) and prints tokens at each
/// container depth without string-splitting raw source lines.
/// </summary>
module ArchSpecBlockFormatter =

    let private pad (indentUnits: int) (unit: string) (content: string) =
        if indentUnits <= 0 || String.IsNullOrEmpty content then content
        else String.Concat(Array.create indentUnits unit) + content

    let private formatTokens (tokens: SyntaxToken[]) : string =
        if tokens.Length = 0 then
            ""
        elif tokens.Length = 1 && tokens.[0].LexKind = TokenKind.Raw then
            tokens.[0].Value
        else
            let sb = System.Text.StringBuilder()
            for i in 0 .. tokens.Length - 1 do
                let cur = tokens.[i]
                if i > 0 then
                    let prev = tokens.[i - 1]
                    let noSpace =
                        prev.LexKind = TokenKind.Dot
                        || cur.LexKind = TokenKind.Dot
                        || prev.LexKind = TokenKind.DotDot
                        || cur.LexKind = TokenKind.DotDot
                        || prev.LexKind = TokenKind.At
                        || prev.LexKind = TokenKind.Bang
                        || prev.LexKind = TokenKind.LParen
                        || cur.LexKind = TokenKind.RParen
                        || cur.LexKind = TokenKind.Comma
                        || (cur.LexKind = TokenKind.LParen && prev.LexKind = TokenKind.Ident && prev.Keyword.IsNone)
                        || (prev.LexKind = TokenKind.Colon && cur.LexKind = TokenKind.Ident && i >= 2 && tokens.[i - 2].LexKind = TokenKind.Ident)
                        || (cur.LexKind = TokenKind.Colon && prev.LexKind = TokenKind.Ident && i + 1 < tokens.Length && (Int32.TryParse(tokens.[i + 1].Text) |> fst))
                    if not noSpace then
                        sb.Append(' ') |> ignore
                sb.Append(cur.Text) |> ignore
            sb.ToString()

    let private dropTrailingBlank (output: ResizeArray<string>) =
        if output.Count > 0 && output.[output.Count - 1].Length = 0 then
            output.RemoveAt(output.Count - 1)

    let private ensureTrailingBlank (output: ResizeArray<string>) =
        if output.Count > 0 && output.[output.Count - 1].Length > 0 then
            output.Add("")

    let formatNode (root: ArchSpecAstNode) (options: ArchSpecFormatOptions) : string =
        let unit = ArchSpecFormatOptions.indentUnit options
        let indentEnabled = options.ArchSpecIndentBlockBody
        let output = ResizeArray<string>()

        let emitLine (depth: int) (tokens: SyntaxToken[]) =
            let text = formatTokens tokens
            let effectiveDepth = if indentEnabled then depth else 0
            output.Add(pad effectiveDepth unit text)

        let rec renderChildren (depth: int) (children: ArchSpecAstNode[]) =
            let mutable prevWasClosedBlock = false
            for idx in 0 .. children.Length - 1 do
                let child = children.[idx]
                match child with
                | ArchSpecAstNode.BlankLine _ ->
                    output.Add("")
                | ArchSpecAstNode.EndBlock endNode ->
                    if options.ArchSpecPreserveBlankLineBeforeEnd then
                        if idx > 0 then
                            match children.[idx - 1] with
                            | ArchSpecAstNode.BlankLine _
                            | ArchSpecAstNode.BlockDeclaration _
                            | ArchSpecAstNode.ModuleDeclaration _ -> ()
                            | _ -> ensureTrailingBlank output
                    else
                        dropTrailingBlank output
                    emitLine (max 0 (depth - 1)) endNode.Tokens
                    prevWasClosedBlock <- false
                | ArchSpecAstNode.ModuleDeclaration m ->
                    if options.ArchSpecBlankLineBetweenBlocks && prevWasClosedBlock then
                        ensureTrailingBlank output
                    emitLine depth m.Tokens
                    renderChildren (depth + 1) m.Members
                    prevWasClosedBlock <- true
                | ArchSpecAstNode.BlockDeclaration b ->
                    if options.ArchSpecBlankLineBetweenBlocks && prevWasClosedBlock then
                        ensureTrailingBlank output
                    emitLine depth b.Tokens
                    renderChildren (depth + 1) b.Members
                    let hasClosingEnd =
                        b.Members |> Array.exists ArchSpecAst.isEndBlock
                    prevWasClosedBlock <- hasClosingEnd
                | other ->
                    if options.ArchSpecBlankLineBetweenBlocks && prevWasClosedBlock then
                        ensureTrailingBlank output
                    emitLine depth (ArchSpecAst.tokens other)
                    prevWasClosedBlock <- false

        match root with
        | ArchSpecAstNode.CompilationUnit cu ->
            renderChildren 0 cu.Members
        | other ->
            renderChildren 0 [| other |]

        String.Join('\n', output)

    let format (text: string) (options: ArchSpecFormatOptions) : string =
        let tree = ArchSpecSurfaceSyntax.parse text
        let formatted = formatNode tree.Root options
        if text.EndsWith('\n') && not (formatted.EndsWith('\n')) then
            formatted + "\n"
        else
            formatted
