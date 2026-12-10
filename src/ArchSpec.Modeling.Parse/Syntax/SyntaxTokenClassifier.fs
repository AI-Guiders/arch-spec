namespace ArchSpec.Modeling.Parse.Syntax

open System
open System.Collections.Generic
open ArchSpec.Modeling.Parse.Lexing

module SyntaxTokenClassifier =

    let private isTrivia kind =
        kind = TokenKind.Newline
        || kind = TokenKind.Eof
        || kind = TokenKind.LineComment
        || kind = TokenKind.DocComment
        || kind = TokenKind.BlockComment

    let private prevNonTrivia (tokens: Token[]) index =
        let mutable i = index - 1
        while i >= 0 && isTrivia tokens.[i].Kind do
            i <- i - 1
        if i >= 0 then Some i else None

    let private nextNonTrivia (tokens: Token[]) index =
        let mutable i = index + 1
        while i < tokens.Length && isTrivia tokens.[i].Kind do
            i <- i + 1
        if i < tokens.Length then Some i else None

    let private identAt (tokens: Token[]) index value =
        tokens.[index].Kind = TokenKind.Ident && ArchSpecKeywords.identEquals tokens.[index].Value value

    let private matchesPhrase (tokens: Token[]) index left right =
        identAt tokens index left
        && match nextNonTrivia tokens index with
           | Some next -> identAt tokens next right
           | None -> false

    let private classifyIdent (tokens: Token[]) index =
        let value = tokens.[index].Value
        match prevNonTrivia tokens index with
        | Some prev when tokens.[prev].Kind = TokenKind.At ->
            if ArchSpecKeywords.isModuleDirective value then ArchSpecSyntaxKind.ModuleHeader
            else ArchSpecSyntaxKind.Identifier
        | Some prev when identAt tokens prev "end" -> ArchSpecSyntaxKind.Keyword
        | _ ->
            match ArchSpecKeyword.tryParse value with
            | Some ArchSpecKeyword.Module -> ArchSpecSyntaxKind.ModuleHeader
            | Some ArchSpecKeyword.End -> ArchSpecSyntaxKind.EndKeyword
            | Some _ -> ArchSpecSyntaxKind.Keyword
            | None ->
                if ArchSpecKeywords.isControlKeyword value then ArchSpecSyntaxKind.Keyword
                else ArchSpecSyntaxKind.Identifier

    let classifyToken (tokens: Token[]) index (token: Token) =
        match token.Kind with
        | TokenKind.LineComment | TokenKind.DocComment | TokenKind.BlockComment -> ArchSpecSyntaxKind.Comment
        | TokenKind.String | TokenKind.Raw | TokenKind.IanaZone -> ArchSpecSyntaxKind.String
        | TokenKind.HexColor | TokenKind.RelativeDay | TokenKind.TimeShift -> ArchSpecSyntaxKind.Number
        | TokenKind.At | TokenKind.Bang -> ArchSpecSyntaxKind.Keyword
        | TokenKind.Eq -> ArchSpecSyntaxKind.Operator
        | TokenKind.TableRow -> ArchSpecSyntaxKind.Table
        | TokenKind.Ident -> classifyIdent tokens index
        | TokenKind.LBrace | TokenKind.RBrace | TokenKind.Comma | TokenKind.Colon | TokenKind.FlowArrow | TokenKind.DotDot | TokenKind.Dot | TokenKind.Slash
        | TokenKind.LBracket | TokenKind.RBracket | TokenKind.LParen | TokenKind.RParen -> ArchSpecSyntaxKind.Punctuation
        | TokenKind.EmptyCell -> ArchSpecSyntaxKind.Keyword
        | TokenKind.Newline | TokenKind.Eof -> failwith "trivia token passed to classifyToken"

    let toSyntaxToken (source: string) (tokens: Token[]) index (token: Token) =
        let tokenText =
            if token.Length > 0 && token.Start >= 0 && token.Start + token.Length <= source.Length then
                source.[token.Start .. token.Start + token.Length - 1]
            else
                token.Value
        let kw =
            if token.Kind = TokenKind.Ident then ArchSpecKeyword.tryParse tokenText
            else None
        { Kind = classifyToken tokens index token
          LexKind = token.Kind
          Keyword = kw
          Text = tokenText
          Value = token.Value
          Span = TextSpan.Create token.Start (max 1 token.Length) }


