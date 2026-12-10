namespace ArchSpec.Modeling.Parse.Syntax

open System.Collections.Generic
open ArchSpec.Modeling.Parse.Lexing

module SyntaxTree =

    /// Block-surface syntax tree (same entry as Code Center concept graph build).
    let parse text = ArchSpecSurfaceSyntax.parse text

    let classifiedSpans (tree: ParseTree) : IReadOnlyList<ArchSpecSyntaxSpan> =
        tree.Tokens
        |> Array.choose (fun token ->
            match token.LexKind with
            | TokenKind.Newline | TokenKind.Eof -> None
            | _ ->
                Some
                    { Start = token.Span.Start
                      Length = token.Span.Length
                      Kind = token.Kind })
        |> fun spans -> spans :> IReadOnlyList<_>

    let findNodeAt (tree: ParseTree) (offset: int) : ArchSpecAstNode option =
        let rec walk (node: ArchSpecAstNode) =
            if not ((ArchSpecAst.span node).Contains offset) then
                None
            else
                let mutable deepest = node

                for child in ArchSpecAst.members node do
                    match walk child with
                    | Some deeper when (ArchSpecAst.span deeper).Contains offset -> deepest <- deeper
                    | _ -> ()

                Some deepest

        walk tree.Root
