namespace ArchSpec.Modeling.Parse.Formatting

open System
open ArchSpec.Modeling.Parse.Lexing

/// Classifies one physical line from already-lexed tokens (no per-line re-lex in syntax tree build).
module BlockSurfaceLineClassifier =

    type LineKind =
        | Blank
        | End of kind: string * id: string option
        | ModuleHeader of kind: string * id: string
        | BlockOpener of endKind: string * endId: string option
        | BraceOpen
        | BraceClose
        | Content

    let private isSignificant kind =
        kind <> TokenKind.Newline
        && kind <> TokenKind.Eof
        && kind <> TokenKind.LineComment
        && kind <> TokenKind.DocComment
        && kind <> TokenKind.BlockComment

    let private significantTokens (tokens: Token list) =
        tokens |> List.filter (fun t -> isSignificant t.Kind)

    let private tryReadOptionalId (tokens: Token list) =
        match tokens with
        | { Kind = TokenKind.Ident; Value = id } :: _ -> Some id
        | _ -> None

    let private hasEquals (tokens: Token list) =
        tokens |> List.exists (fun t -> t.Kind = TokenKind.Eq)

    let private (|Kw|_|) (token: Token) : ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword option =
        if token.Kind = TokenKind.Ident then
            ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.tryParse token.Value
        else
            None

    /// Classify a line from tokens between newlines using typed `ArchSpecKeyword` active patterns.
    let classifyLineTokens (tokens: Token list) : LineKind =
        let tokens = significantTokens tokens

        if tokens.IsEmpty then
            Blank
        else
            let tokens =
                match tokens with
                | { Kind = TokenKind.Ident; Value = g } :: (Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.From :: _ as rest)
                    when String.Equals(g, "global", StringComparison.OrdinalIgnoreCase) -> rest
                | other -> other
            match tokens with
            | [ { Kind = TokenKind.LBrace } ] -> BraceOpen
            | { Kind = TokenKind.RBrace } :: _ -> BraceClose
            | Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.End :: { Kind = TokenKind.Ident; Value = kind } :: rest ->
                End(kind, tryReadOptionalId rest)
            | Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Module :: { Kind = TokenKind.Ident; Value = kind } :: { Kind = TokenKind.Ident; Value = id } :: _ ->
                ModuleHeader(kind, id)
            | { Kind = TokenKind.Ident; Value = kw } :: { Kind = TokenKind.Ident; Value = subKind } :: { Kind = TokenKind.Ident; Value = id } :: _
                when String.Equals(kw, "template", StringComparison.OrdinalIgnoreCase)
                     && (String.Equals(subKind, "report", StringComparison.OrdinalIgnoreCase)
                         || String.Equals(subKind, "doc", StringComparison.OrdinalIgnoreCase)
                         || String.Equals(subKind, "documentation", StringComparison.OrdinalIgnoreCase)) ->
                ModuleHeader("template", id)
            | { Kind = TokenKind.Ident; Value = kw } :: { Kind = TokenKind.Ident; Value = id } :: _
                when ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.isNamedBlockKeyword kw && id <> "as" ->
                BlockOpener(kw, Some id)
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Layout)
              :: Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Grid) :: _ ->
                BlockOpener("grid", None)
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Toolbar)
              :: Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Chrome) :: _ ->
                BlockOpener("chrome", None)
            | Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.On
              :: Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Click) :: _ ->
                BlockOpener("click", None)
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Filters)
              :: Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Chrome) :: _ ->
                BlockOpener("chrome", None)
            | Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.From :: rest when
                rest |> List.exists (function Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Import -> true | _ -> false) ->
                let importIdx =
                    rest
                    |> List.findIndex (function Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Import -> true | _ -> false)
                let nsTokens = rest |> List.take importIdx
                let afterImport = rest |> List.skip (importIdx + 1)
                let nsName = nsTokens |> List.map (fun t -> t.Value) |> String.concat ""
                match afterImport with
                | []
                | [ { Kind = TokenKind.LBrace } ] ->
                    BlockOpener("import", Some nsName)
                | _ ->
                    Content
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Transform)
              :: Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Use :: { Kind = TokenKind.Ident; Value = pluginId } :: _ ->
                BlockOpener("transform", Some pluginId)
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Transform)
              :: Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Series) :: _ ->
                BlockOpener("series", None)
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Transform) :: _ ->
                Content
            | tokens when hasEquals tokens -> Content
            | Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Filter) :: _ -> Content
            | Kw ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Use :: _ -> Content
            | { Kind = TokenKind.Bang } :: _ -> Content
            | (Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block blk) as tok)
              :: { Kind = TokenKind.Colon }
              :: { Kind = TokenKind.Ident; Value = w } :: rest
              when (blk = ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.VStack
                    || blk = ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.HStack)
                   && (Int32.TryParse w |> fst)
                   && (match rest with [] | [ { Kind = TokenKind.LBrace } ] -> true | _ -> false) ->
                BlockOpener(tok.Value, None)
            | _ :: { Kind = TokenKind.Colon } :: _ ->
                Content
            | [ Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block ArchSpec.Modeling.Parse.Syntax.ArchSpecBlockKeyword.Diagram) ] ->
                Content
            | (Kw (ArchSpec.Modeling.Parse.Syntax.ArchSpecKeyword.Block _) as tok) :: _ ->
                BlockOpener(tok.Value, None)
            | _ -> Content

    let classifyTrimmedLine (trimmed: string) : LineKind =
        if String.IsNullOrWhiteSpace trimmed then
            Blank
        elif trimmed = "{" then
            BraceOpen
        elif trimmed = "}" || trimmed.StartsWith("}", StringComparison.Ordinal) then
            BraceClose
        else
            let tokens =
                ArchSpecLexer.tokenize trimmed
                |> Seq.filter (fun t -> isSignificant t.Kind)
                |> Seq.toList

            classifyLineTokens tokens
