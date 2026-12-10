namespace ArchSpec.Modeling.Parse.Syntax

open System
open ArchSpec.Modeling.Parse.Lexing

module ArchSpecAst =

    let id (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.CompilationUnit n -> n.Id
        | ArchSpecAstNode.ModuleDeclaration n -> n.Id
        | ArchSpecAstNode.BlockDeclaration n -> n.Id
        | ArchSpecAstNode.CardReference n -> n.Id
        | ArchSpecAstNode.EndBlock n -> n.Id
        | ArchSpecAstNode.Line n -> n.Id
        | ArchSpecAstNode.BlankLine n -> n.Id
        | ArchSpecAstNode.ImportDeclaration n -> n.Id
        | ArchSpecAstNode.TypeFieldDeclaration n -> n.Id
        | ArchSpecAstNode.PropertyAssignment n -> n.Id
        | ArchSpecAstNode.PortDeclaration n -> n.Id
        | ArchSpecAstNode.FlowLinkDeclaration n -> n.Id
        | ArchSpecAstNode.ClauseDeclaration n -> n.Id
        | ArchSpecAstNode.GridRowDeclaration n -> n.Id
        | ArchSpecAstNode.TableRowDeclaration n -> n.Id

    let span (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.CompilationUnit n -> n.Span
        | ArchSpecAstNode.ModuleDeclaration n -> n.Span
        | ArchSpecAstNode.BlockDeclaration n -> n.Span
        | ArchSpecAstNode.CardReference n -> n.Span
        | ArchSpecAstNode.EndBlock n -> n.Span
        | ArchSpecAstNode.Line n -> n.Span
        | ArchSpecAstNode.BlankLine n -> n.Span
        | ArchSpecAstNode.ImportDeclaration n -> n.Span
        | ArchSpecAstNode.TypeFieldDeclaration n -> n.Span
        | ArchSpecAstNode.PropertyAssignment n -> n.Span
        | ArchSpecAstNode.PortDeclaration n -> n.Span
        | ArchSpecAstNode.FlowLinkDeclaration n -> n.Span
        | ArchSpecAstNode.ClauseDeclaration n -> n.Span
        | ArchSpecAstNode.GridRowDeclaration n -> n.Span
        | ArchSpecAstNode.TableRowDeclaration n -> n.Span

    let members (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.CompilationUnit n -> n.Members
        | ArchSpecAstNode.ModuleDeclaration n -> n.Members
        | ArchSpecAstNode.BlockDeclaration n -> n.Members
        | _ -> Array.empty

    let tokens (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.ModuleDeclaration n -> n.Tokens
        | ArchSpecAstNode.BlockDeclaration n -> n.Tokens
        | ArchSpecAstNode.CardReference n -> n.Tokens
        | ArchSpecAstNode.EndBlock n -> n.Tokens
        | ArchSpecAstNode.Line n -> n.Tokens
        | ArchSpecAstNode.ImportDeclaration n -> n.Tokens
        | ArchSpecAstNode.TypeFieldDeclaration n -> n.Tokens
        | ArchSpecAstNode.PropertyAssignment n -> n.Tokens
        | ArchSpecAstNode.PortDeclaration n -> n.Tokens
        | ArchSpecAstNode.FlowLinkDeclaration n -> n.Tokens
        | ArchSpecAstNode.ClauseDeclaration n -> n.Tokens
        | ArchSpecAstNode.GridRowDeclaration n -> n.Tokens
        | ArchSpecAstNode.TableRowDeclaration n -> n.Tokens
        | _ -> Array.empty

    let withSpan (node: ArchSpecAstNode) (newSpan: TextSpan) (newMembers: ArchSpecAstNode[]) =
        match node with
        | ArchSpecAstNode.CompilationUnit n -> ArchSpecAstNode.CompilationUnit { n with Span = newSpan; Members = newMembers }
        | ArchSpecAstNode.ModuleDeclaration n -> ArchSpecAstNode.ModuleDeclaration { n with Span = newSpan; Members = newMembers }
        | ArchSpecAstNode.BlockDeclaration n -> ArchSpecAstNode.BlockDeclaration { n with Span = newSpan; Members = newMembers }
        | _ -> node

    let nodeKind (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.CompilationUnit _ -> ArchSpecAstNodeKind.CompilationUnit
        | ArchSpecAstNode.ModuleDeclaration _ -> ArchSpecAstNodeKind.ModuleDeclaration
        | ArchSpecAstNode.BlockDeclaration _ -> ArchSpecAstNodeKind.BlockDeclaration
        | ArchSpecAstNode.CardReference _ -> ArchSpecAstNodeKind.CardReference
        | ArchSpecAstNode.EndBlock _ -> ArchSpecAstNodeKind.EndBlock
        | ArchSpecAstNode.Line _ -> ArchSpecAstNodeKind.Line
        | ArchSpecAstNode.BlankLine _ -> ArchSpecAstNodeKind.BlankLine
        | ArchSpecAstNode.ImportDeclaration _ -> ArchSpecAstNodeKind.ImportDeclaration
        | ArchSpecAstNode.TypeFieldDeclaration _ -> ArchSpecAstNodeKind.TypeFieldDeclaration
        | ArchSpecAstNode.PropertyAssignment _ -> ArchSpecAstNodeKind.PropertyAssignment
        | ArchSpecAstNode.PortDeclaration _ -> ArchSpecAstNodeKind.PortDeclaration
        | ArchSpecAstNode.FlowLinkDeclaration _ -> ArchSpecAstNodeKind.FlowLinkDeclaration
        | ArchSpecAstNode.ClauseDeclaration _ -> ArchSpecAstNodeKind.ClauseDeclaration
        | ArchSpecAstNode.GridRowDeclaration _ -> ArchSpecAstNodeKind.GridRowDeclaration
        | ArchSpecAstNode.TableRowDeclaration _ -> ArchSpecAstNodeKind.TableRowDeclaration

    let isEndBlock (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.EndBlock _ -> true
        | _ -> false

    let outlineLabel (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.ModuleDeclaration n ->
            match n.Directive with
            | ArchSpecModuleDirective.Dashboard id -> $"module dashboard {id}"
            | ArchSpecModuleDirective.Tab id -> $"module tab {id}"
            | ArchSpecModuleDirective.Module(kind, id) -> $"module {ArchSpecModuleKind.toKeyword kind} {id}"
        | ArchSpecAstNode.BlockDeclaration n ->
            match n.Opener with
            | ArchSpecBlockOpener.Named(keyword, identifier) ->
                $"{ArchSpecBlockKeyword.toEndName keyword} {identifier}"
            | ArchSpecBlockOpener.Anonymous keyword -> ArchSpecBlockKeyword.toEndName keyword
        | ArchSpecAstNode.CardReference n -> $"card {n.CardId}"
        | ArchSpecAstNode.EndBlock n ->
            match n.EndId with
            | Some id -> $"end {ArchSpecBlockKeyword.toEndName n.EndKeyword} {id}"
            | None -> $"end {ArchSpecBlockKeyword.toEndName n.EndKeyword}"
        | _ ->
            String.Join(" ", tokens node |> Array.map (fun token -> token.Text)).Trim()

    /// Trivia: blank lines and comment-only lines. Grammar, concepts and rules ignore them.
    let isTrivia (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.BlankLine _ -> true
        | ArchSpecAstNode.Line n ->
            not (Array.isEmpty n.Tokens)
            && n.Tokens
               |> Array.forall (fun token ->
                   token.LexKind = TokenKind.LineComment
                   || token.LexKind = TokenKind.DocComment
                   || token.LexKind = TokenKind.BlockComment)
        | _ -> false

    /// Try to extract a doc-comment line from a trivia `Line` node (`/// ...`).
    let tryDocCommentLine (node: ArchSpecAstNode) : string option =
        match node with
        | ArchSpecAstNode.Line n when
            n.Tokens.Length = 1 && n.Tokens.[0].LexKind = TokenKind.DocComment ->
            Some n.Tokens.[0].Value
        | _ -> None

    /// Walk all container bodies in `root` and build a map `NodeId -> Markdown doc comment`
    /// from contiguous `///` doc-comment lines immediately preceding each declaration node (ARCHSPEC-ADR-0138).
    let collectLeadingDocs (root: ArchSpecAstNode) : System.Collections.Generic.IReadOnlyDictionary<AIGuiders.Platform.Modeling.Core.Identity.NodeId, string> =
        let result = System.Collections.Generic.Dictionary<AIGuiders.Platform.Modeling.Core.Identity.NodeId, string>()
        let rec walkChildren (children: ArchSpecAstNode[]) (inheritedPending: ResizeArray<string>) =
            let pending = inheritedPending
            for child in children do
                match tryDocCommentLine child with
                | Some docLine ->
                    pending.Add docLine
                | None ->
                    match child with
                    | ArchSpecAstNode.BlankLine _ ->
                        pending.Clear()
                    | _ when isTrivia child ->
                        // Regular `//` or `/* */` comment does not add to doc, nor does it attach
                        ()
                    | _ ->
                        if pending.Count > 0 then
                            let md = String.Join("\n", pending).Trim()
                            if not (String.IsNullOrWhiteSpace md) then
                                result.[id child] <- md
                            pending.Clear()

                        let childMembers = members child
                        if childMembers.Length > 0 then
                            walkChildren childMembers (ResizeArray<string>())

        let rootMembers = members root
        if rootMembers.Length > 0 then
            walkChildren rootMembers (ResizeArray<string>())
        result :> System.Collections.Generic.IReadOnlyDictionary<_, _>

    let isOutlineNode (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.ModuleDeclaration _
        | ArchSpecAstNode.BlockDeclaration _
        | ArchSpecAstNode.CardReference _ -> true
        | _ -> false

    /// Semantic concept-bearing AST node (containers + typed member declarations).
    let isConceptNode (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.ModuleDeclaration _
        | ArchSpecAstNode.BlockDeclaration _
        | ArchSpecAstNode.CardReference _
        | ArchSpecAstNode.ImportDeclaration _
        | ArchSpecAstNode.TypeFieldDeclaration _
        | ArchSpecAstNode.PropertyAssignment _
        | ArchSpecAstNode.PortDeclaration _
        | ArchSpecAstNode.FlowLinkDeclaration _
        | ArchSpecAstNode.ClauseDeclaration _
        | ArchSpecAstNode.GridRowDeclaration _
        | ArchSpecAstNode.TableRowDeclaration _ -> true
        | _ -> false

    /// Display title from `as "…"` on the opener/header line, when present.
    let tryTitle (node: ArchSpecAstNode) =
        let tokens = tokens node

        tokens
        |> Array.tryFindIndex (fun token -> token.Text = "as")
        |> Option.bind (fun index ->
            if index + 1 < tokens.Length then
                let next = tokens.[index + 1]

                if next.LexKind = TokenKind.String then
                    Some next.Value
                else
                    None
            else
                None)

    let rec hasClosingEndBlock (node: ArchSpecAstNode) (keyword: ArchSpecBlockKeyword) (identifier: string option) =
        match node with
        | ArchSpecAstNode.EndBlock n when n.EndKeyword = keyword ->
            match identifier, n.EndId with
            | Some openerId, Some endId -> String.Equals(openerId, endId, StringComparison.Ordinal)
            | Some _, None -> true
            | None, Some _ -> false
            | None, None -> true
        | _ -> members node |> Array.exists (fun child -> hasClosingEndBlock child keyword identifier)

    let rec descendants (node: ArchSpecAstNode) =
        seq {
            yield node

            for child in members node do
                yield! descendants child
        }

    /// Deepest <see cref="ArchSpecAstNode"/> in <paramref name="root"/> whose span contains <paramref name="offset"/>.
    let rec tryFindNodeAt (offset: int) (root: ArchSpecAstNode) : ArchSpecAstNode option =
        let s = span root
        if offset < s.Start || offset > s.End then
            None
        else
            let childMatch =
                members root
                |> Array.tryPick (tryFindNodeAt offset)
            match childMatch with
            | Some deeper -> Some deeper
            | None -> Some root

    /// Canonical outline label of the deepest AST node at <paramref name="offset"/>.
    let outlineLabelAt (offset: int) (root: ArchSpecAstNode) : string =
        match tryFindNodeAt offset root with
        | Some node -> outlineLabel node
        | None -> "reference"
