namespace ArchSpec.Modeling.Parse.DataFlow

open System
open System.Collections.Generic
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Syntax

/// <c>ports</c> … <c>end ports</c> — <c>input stream|scalar Name: Type</c>, <c>output stream Name: Type</c>.
module FlowPortsParser =

    [<RequireQualifiedAccess>]
    type PortShape =
        | Stream
        | Scalar

    type ParsedPortDecl =
        { Name: string
          ValueType: string
          Shape: PortShape }

    /// <summary><c>param name: type = default</c> — typed widget-value port (ADR-0120).</summary>
    type ParsedParamDecl =
        { Name: string
          ValueType: string
          Default: string option
          ColumnBinding: string option }

    type ParsedPorts =
        { Inputs: ParsedPortDecl[]
          Outputs: ParsedPortDecl[]
          Params: ParsedParamDecl[]
          DefaultInput: string option
          DefaultOutput: string option }

    let toDashPortType (decl: ParsedPortDecl) =
        match decl.Shape with
        | PortShape.Stream -> DashPortType.Stream decl.ValueType
        | PortShape.Scalar -> DashPortType.Scalar decl.ValueType

    let private validateDefaultPort (role: string) (name: string) (decls: ParsedPortDecl[]) (spanOffset: int option) =
        if String.IsNullOrWhiteSpace name then
            raise (ArchSpecParseException($"default {role} requires a port name.", ?sourceOffset = spanOffset))

        if not (decls |> Array.exists (fun d -> String.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase))) then
            raise (ArchSpecParseException($"default {role} '{name}' is not declared in this ports block.", ?sourceOffset = spanOffset))

    /// <summary>ADR-0130: project <see cref="ParsedPorts"/> directly from a typed
    /// ports-block AST (<c>ArchSpecAstNode</c> members), raising <see cref="ArchSpecParseException"/>
    /// on any malformed member.</summary>
    let projectPortsFromAst (members: ArchSpecAstNode[]) : ParsedPorts =
        let inputs = ResizeArray<ParsedPortDecl>()
        let outputs = ResizeArray<ParsedPortDecl>()
        let paramsDecls = ResizeArray<ParsedParamDecl>()
        let mutable defaultInput = None
        let mutable defaultInputOffset = None
        let mutable defaultOutput = None
        let mutable defaultOutputOffset = None

        for memberNode in members do
            match memberNode with
            | ArchSpecAstNode.PortDeclaration decl ->
                let shape =
                    match decl.PortShape with
                    | Some PortShapeSyntax.Scalar -> PortShape.Scalar
                    | _ -> PortShape.Stream

                match decl.Role with
                | PortDeclRole.PortInput ->
                    inputs.Add { Name = decl.PortName; ValueType = decl.ValueType |> Option.defaultValue ""; Shape = shape }
                | PortDeclRole.PortOutput ->
                    if shape = PortShape.Scalar then
                        raise (ArchSpecParseException("output ports must be stream (row batch).", decl.Span.Start))
                    outputs.Add { Name = decl.PortName; ValueType = decl.ValueType |> Option.defaultValue ""; Shape = shape }
                | PortDeclRole.PortParam ->
                    paramsDecls.Add
                        { Name = decl.PortName
                          ValueType = decl.ValueType |> Option.defaultValue ""
                          Default = decl.DefaultValue
                          ColumnBinding = decl.ColumnBinding }
            | ArchSpecAstNode.ClauseDeclaration clause ->
                match clause.Kind with
                | ClauseKind.DefaultPortClause(direction, portName) ->
                    match direction with
                    | PortDirection.Input ->
                        defaultInput <- Some portName
                        defaultInputOffset <- Some clause.Span.Start
                    | PortDirection.Output ->
                        defaultOutput <- Some portName
                        defaultOutputOffset <- Some clause.Span.Start
                | _ ->
                    let lineText = clause.Tokens |> Array.map (fun t -> t.Text) |> String.concat " "
                    raise (ArchSpecParseException($"Unexpected clause '{lineText}' in ports block.", clause.Span.Start))
            | ArchSpecAstNode.BlankLine _
            | ArchSpecAstNode.EndBlock _ -> ()
            | memberNode when ArchSpecAst.isTrivia memberNode -> ()
            | other ->
                let portScope = ArchSpecGrammarGraph.GrammarScope.Block(ArchSpecBlockKeyword.Ports, None, ArchSpecGrammarGraph.GrammarScope.Root)
                let offendingSpan, message = ArchSpecGrammarGraph.diagnoseStatementTokens portScope other
                raise (ArchSpecParseException(message, offendingSpan.Start))

        let inputsArr = inputs.ToArray()
        let outputsArr = outputs.ToArray()

        defaultInput |> Option.iter (fun name -> validateDefaultPort "input" name inputsArr defaultInputOffset)
        defaultOutput |> Option.iter (fun name -> validateDefaultPort "output" name outputsArr defaultOutputOffset)

        { Inputs = inputsArr
          Outputs = outputsArr
          Params = paramsDecls.ToArray()
          DefaultInput = defaultInput
          DefaultOutput = defaultOutput }

    /// Compatibility wrapper returning `Some` over `projectPortsFromAst`.
    let tryProjectPortsFromAst (members: ArchSpecAstNode[]) : ParsedPorts option =
        try
            Some(projectPortsFromAst members)
        with :? ArchSpecParseException -> None
