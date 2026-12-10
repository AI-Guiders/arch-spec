namespace ArchSpec.Modeling.Parse.Toolbar

open System
open System.Collections.Generic
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse
open ArchSpec.Modeling.Parse.Lexing
open ArchSpec.Modeling.Parse.Syntax

[<CLIMutable>]
type CommandBindingDef =
    { Alias: string
      Target: string
      Shortcut: string option
      Label: string option }

module CommandAliasesParser =

    let private commandDeclaration (addRow: CommandBindingDef -> unit) : Construct.Declaration<CommandBindingDef> =
        { Name = "commands"
          Vocabulary = [ "id"; "alias"; "name"; "target"; "filter"; "command"; "shortcut"; "melody"; "gesture"; "label"; "title" ]
          CellsToRow = fun m ->
              let aliasName =
                  Construct.tryCell m "alias"
                  |> Option.orElse (Construct.tryCell m "id")
                  |> Option.orElse (Construct.tryCell m "name")
                  |> Option.map Construct.unquote
                  |> Option.defaultWith (fun () ->
                      raise (ArchSpecMissingMemberException("alias", "commands table row requires an 'alias' (or 'id'/'name') cell.")))

              let target =
                  Construct.tryCell m "target"
                  |> Option.orElse (Construct.tryCell m "filter")
                  |> Option.orElse (Construct.tryCell m "command")
                  |> Option.map Construct.unquote
                  |> Option.defaultWith (fun () ->
                      raise (ArchSpecMissingMemberException("target", $"commands row '{aliasName}' requires a 'target' (or 'filter'/'command') cell.")))

              let shortcut =
                  Construct.tryCell m "shortcut"
                  |> Option.orElse (Construct.tryCell m "melody")
                  |> Option.orElse (Construct.tryCell m "gesture")
                  |> Option.map Construct.unquote

              let label =
                  Construct.tryCell m "label"
                  |> Option.orElse (Construct.tryCell m "title")
                  |> Option.map Construct.unquote

              { Alias = aliasName.Trim()
                Target = target.Trim()
                Shortcut = shortcut
                Label = label }
          ConstructRow = addRow }

        /// Project a `commands … end commands` block or `module commands <id>` body from AST members via Tier 2 (`Construct.Declaration<CommandBindingDef>`).
    let projectBindingsFromAst (members: ArchSpecAstNode[]) : CommandBindingDef[] =
        let rows = ResizeArray<CommandBindingDef>()
        let decl = commandDeclaration rows.Add

        let tryProjectLine (node: ArchSpecAstNode) : (string * string) seq option =
            match node with
            | ArchSpecAstNode.PropertyAssignment p when not p.KeyPath.IsQualified ->
                Some(seq { yield "alias", p.Key; yield "target", Construct.unquote p.ValueText })
            | _ -> None

        Construct.projectAstWithLines
            decl
            (Some(ArchSpecBlockKeyword.Other "command"))
            "alias"
            (Some tryProjectLine)
            members

        for node in members do
            match node with
            | ArchSpecAstNode.BlockDeclaration b when b.Opener = ArchSpecBlockOpener.Anonymous ArchSpecBlockKeyword.Commands ->
                Construct.projectAstWithLines
                    decl
                    (Some(ArchSpecBlockKeyword.Other "command"))
                    "alias"
                    (Some tryProjectLine)
                    b.Members
            | _ -> ()

        rows.ToArray()

    let private parseModuleDeclaration (members: ArchSpecAstNode[]) =
        let bindings = projectBindingsFromAst members
        let result = Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        for row in bindings do
            result.[row.Alias] <- row.Target
        result :> IReadOnlyDictionary<_, _>

    let projectFromAst (members: ArchSpecAstNode[]) : IReadOnlyDictionary<string, string> =
        let result = parseModuleDeclaration members
        if result.Count = 0 then
            raise (ArchSpecParseException("commands block requires at least one entry."))
        result

    let parseEnvelope (env: UnitGrammar.UnitEnvelope) : IReadOnlyDictionary<string, string> =
        parseModuleDeclaration env.Body

    let parseModule (text: string) : IReadOnlyDictionary<string, string> =
        UnitGrammar.parseUnit (ArchSpecModuleKind.Custom "commands") parseEnvelope text

    let parse (reader: TokenReader) : IReadOnlyDictionary<string, string> =
        BlockSyntax.beginBlock reader
        reader.SkipNewlines()
        let startOffset = reader.Tokens.[reader.TokenIndex].Start

        while not reader.IsEof && not (BlockSyntax.isBlockEnd reader "commands" None) do
            reader.SkipNewlines()
            if not (BlockSyntax.isBlockEnd reader "commands" None) then
                reader.Advance()

        let endOffset = reader.Tokens.[reader.TokenIndex].Start
        BlockSyntax.expectBlockEnd reader "commands" None

        let body =
            match reader.SourceText with
            | Some src when endOffset >= startOffset && endOffset <= src.Length ->
                src.Substring(startOffset, endOffset - startOffset)
            | _ -> ""

        let tree = ArchSpecSurfaceSyntax.parse $"commands\n{body}\nend commands"
        let members =
            match tree.Root with
            | ArchSpecAstNode.CompilationUnit cu ->
                cu.Members
                |> Array.tryPick (function
                    | ArchSpecAstNode.BlockDeclaration b when b.Opener = ArchSpecBlockOpener.Anonymous ArchSpecBlockKeyword.Commands ->
                        Some b.Members
                    | _ -> None)
                |> Option.defaultValue cu.Members
            | other -> ArchSpecAst.members other
        projectFromAst members
