namespace ArchSpec.Modeling.Parse.DataFlow

open System
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse
open ArchSpec.Modeling.Parse.Lexing

/// Flow links: <c>producer [outPort] -&gt; [inPort] consumer</c> (brackets = port names; left = output, right = input).
module FlowLinkParser =

    let private readDottedSameLine (reader: TokenReader) =
        let root = reader.ReadIdentSameLine()

        let rec extend (left: string) =
            if reader.IsOnNewline() then
                left
            elif not (reader.IsAt TokenKind.Dot) then
                left
            else
                reader.Advance()

                if reader.IsOnNewline() then
                    raise (ArchSpecParseException("flow link endpoint requires an identifier after '.'."))

                extend $"{left}.{reader.ReadIdentSameLine()}"

        extend root

    /// Reads a link endpoint (e.g. <c>host.chrome.card.events_detail</c>) on the current line.
    let readEndpointSameLine (reader: TokenReader) =
        if reader.IsOnNewline() then
            raise (ArchSpecParseException("flow link endpoint is required."))

        readDottedSameLine reader

    /// Optional <c>[port]</c> on the same line (output side before arrow, input side after arrow).
    let tryReadBracketPortSameLine (reader: TokenReader) =
        if reader.IsOnNewline() then
            None
        elif reader.RawKind <> TokenKind.LBracket then
            None
        else
            reader.Advance()
            let portName = readDottedSameLine reader

            if String.IsNullOrWhiteSpace portName then
                raise (ArchSpecParseException("flow link port name is required inside []."))

            if reader.RawKind <> TokenKind.RBracket then
                raise (ArchSpecParseException("flow link port requires closing ']'."))

            reader.Advance()
            Some portName

    let tryParseLink (reader: TokenReader) (fromNode: string) (fromPort: string option) =
        if not (reader.IsAt TokenKind.FlowArrow) then
            None
        else
            reader.Advance()
            let toPortFromBracket = tryReadBracketPortSameLine reader
            let toNode = readEndpointSameLine reader

            if String.IsNullOrWhiteSpace toNode then
                raise (ArchSpecParseException("flow link requires a target node after ->."))

            Some
                { FromNode = fromNode
                  FromPort = fromPort
                  ToNode = toNode
                  ToPort = toPortFromBracket }

    /// <summary>ADR-0130 slice 2: project flow links from typed AST members. None when
    /// any member is neither a link, trivia, nor a blank — the caller falls back.</summary>
    let tryProjectLinksFromAst (members: ArchSpec.Modeling.Parse.Syntax.ArchSpecAstNode[]) : FlowLinkDef list option =
        let mutable ok = true
        let links = ResizeArray<FlowLinkDef>()

        for memberNode in members do
            match memberNode with
            | ArchSpec.Modeling.Parse.Syntax.ArchSpecAstNode.FlowLinkDeclaration link ->
                links.Add
                    { FromNode = link.FromNode
                      FromPort = link.FromPort
                      ToNode = link.ToNode
                      ToPort = link.ToPort }
            | ArchSpec.Modeling.Parse.Syntax.ArchSpecAstNode.BlankLine _
            | ArchSpec.Modeling.Parse.Syntax.ArchSpecAstNode.EndBlock _ -> ()
            | memberNode when ArchSpec.Modeling.Parse.Syntax.ArchSpecAst.isTrivia memberNode -> ()
            | _ -> ok <- false

        if ok then Some(List.ofSeq links) else None
