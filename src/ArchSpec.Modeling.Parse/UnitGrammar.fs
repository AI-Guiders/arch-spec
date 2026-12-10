namespace ArchSpec.Modeling.Parse

open System
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Syntax

/// <summary>Unified container &amp; unit grammar over the typed syntax tree (ADR-0130):
/// both <c>module &lt;kind&gt; &lt;id&gt;</c> and <c>&lt;block&gt; [&lt;id&gt;]</c> share the same
/// <see cref="ContainerView"/> over <see cref="ArchSpecAstNode"/> members.</summary>
module UnitGrammar =

    /// Structured projection of any container's (`ModuleDeclaration` or `BlockDeclaration`) body members.
    type ContainerView =
        { Properties: PropertySyntax[]
          Clauses: ClauseSyntax[]
          Blocks: BlockDeclarationSyntax[]
          GridRows: GridRowSyntax[]
          TableRows: TableRowSyntax[]
          FlowLinks: FlowLinkSyntax[]
          TypeFields: TypeFieldSyntax[]
          Ports: PortDeclarationSyntax[]
          Body: ArchSpecAstNode[] }

    type UnitEnvelope =
        { Kind: ArchSpecModuleKind
          Id: string
          Namespace: string option
          Imports: ImportDeclarationSyntax[]
          Body: ArchSpecAstNode[]
          View: ContainerView
          ModuleNode: ModuleDeclarationSyntax }

    /// Build a <see cref="ContainerView"/> from any container's member array (unit or block).
    let view (members: ArchSpecAstNode[]) : ContainerView =
        let properties = ResizeArray<PropertySyntax>()
        let clauses = ResizeArray<ClauseSyntax>()
        let blocks = ResizeArray<BlockDeclarationSyntax>()
        let gridRows = ResizeArray<GridRowSyntax>()
        let tableRows = ResizeArray<TableRowSyntax>()
        let flowLinks = ResizeArray<FlowLinkSyntax>()
        let typeFields = ResizeArray<TypeFieldSyntax>()
        let ports = ResizeArray<PortDeclarationSyntax>()
        let body = ResizeArray<ArchSpecAstNode>()

        for node in members do
            match node with
            | ArchSpecAstNode.BlankLine _
            | ArchSpecAstNode.EndBlock _ -> ()
            | n when ArchSpecAst.isTrivia n -> ()
            | ArchSpecAstNode.PropertyAssignment p ->
                properties.Add p
                body.Add node
            | ArchSpecAstNode.ClauseDeclaration c ->
                clauses.Add c
                body.Add node
            | ArchSpecAstNode.BlockDeclaration b ->
                blocks.Add b
                body.Add node
            | ArchSpecAstNode.GridRowDeclaration g ->
                gridRows.Add g
                body.Add node
            | ArchSpecAstNode.TableRowDeclaration t ->
                tableRows.Add t
                body.Add node
            | ArchSpecAstNode.FlowLinkDeclaration l ->
                flowLinks.Add l
                body.Add node
            | ArchSpecAstNode.TypeFieldDeclaration f ->
                typeFields.Add f
                body.Add node
            | ArchSpecAstNode.PortDeclaration p ->
                ports.Add p
                body.Add node
            | other ->
                body.Add other

        { Properties = properties.ToArray()
          Clauses = clauses.ToArray()
          Blocks = blocks.ToArray()
          GridRows = gridRows.ToArray()
          TableRows = tableRows.ToArray()
          FlowLinks = flowLinks.ToArray()
          TypeFields = typeFields.ToArray()
          Ports = ports.ToArray()
          Body = body.ToArray() }

    /// If a unit body wraps its members in an optional inner block of the given keyword
    /// (e.g. `presentation … end presentation` inside `module presentation`, `transform series` inside `module transform`,
    /// or `palette … end palette` inside `module palette`), flatten that inner block's members into the body stream.
    let unwrapOptionalBlock (keyword: ArchSpecBlockKeyword) (members: ArchSpecAstNode[]) : ArchSpecAstNode[] =
        members
        |> Array.collect (function
            | ArchSpecAstNode.BlockDeclaration b when b.Opener = ArchSpecBlockOpener.Anonymous keyword ->
                b.Members
            | other -> [| other |])

    let private directiveToKindAndId (directive: ArchSpecModuleDirective) =
        match directive with
        | ArchSpecModuleDirective.Dashboard id -> ArchSpecModuleKind.Dashboard, id
        | ArchSpecModuleDirective.Tab id -> ArchSpecModuleKind.Section, id
        | ArchSpecModuleDirective.Module(kind, id) -> kind, id

    let private kindMatches (expected: ArchSpecModuleKind) (actual: ArchSpecModuleKind) =
        match expected, actual with
        | ArchSpecModuleKind.Flow _, ArchSpecModuleKind.Flow _ -> true
        | _ -> expected = actual

    let private buildEnvelope (m: ModuleDeclarationSyntax) (actualKind: ArchSpecModuleKind) (id: string) : UnitEnvelope =
        if String.IsNullOrWhiteSpace id then
            let kw = ArchSpecModuleKind.toKeyword actualKind
            raise (ArchSpecUnitHeaderException($"'module {kw}' requires an identifier.", m.Span.Start))

        let mutable ns: string option = None
        let imports = ResizeArray<ImportDeclarationSyntax>()
        let body = ResizeArray<ArchSpecAstNode>()

        for child in m.Members do
            match child with
            | ArchSpecAstNode.ClauseDeclaration c ->
                match c.Kind with
                | ClauseKind.NamespaceClause n ->
                    if ns.IsNone then
                        ns <- Some n
                | _ -> body.Add child
            | ArchSpecAstNode.ImportDeclaration imp ->
                imports.Add imp
            | ArchSpecAstNode.BlockDeclaration b when
                (match b.Opener with
                 | ArchSpecBlockOpener.Named(ArchSpecBlockKeyword.ImportBlock, _) -> true
                 | ArchSpecBlockOpener.Named(ArchSpecBlockKeyword.Other kw, _) ->
                     String.Equals(kw, "import", StringComparison.OrdinalIgnoreCase)
                 | _ -> false) ->
                let nsTarget =
                    match b.Opener with
                    | ArchSpecBlockOpener.Named(_, ns) -> ns
                    | _ -> ""
                for memberNode in b.Members do
                    match memberNode with
                    | ArchSpecAstNode.PropertyAssignment p ->
                        imports.Add(
                            { Id = p.Id
                              Span = p.Span
                              Keyword = "import"
                              Kind = Some p.Key
                              ImportKind = ImportKindRegistry.tryFindByKeyword p.Key
                              TargetPath = DotSyntax.parse nsTarget
                              Target = nsTarget
                              Alias = Some p.ValueText
                              Tokens = p.Tokens }
                        )
                    | ArchSpecAstNode.Line l ->
                        let identTokens =
                            l.Tokens
                            |> Array.filter (fun t -> t.LexKind = ArchSpec.Modeling.Parse.Lexing.TokenKind.Ident)
                        if identTokens.Length >= 1 then
                            let k = identTokens.[0].Text
                            imports.Add(
                                { Id = l.Id
                                  Span = l.Span
                                  Keyword = "import"
                                  Kind = Some k
                                  ImportKind = ImportKindRegistry.tryFindByKeyword k
                                  TargetPath = DotSyntax.parse nsTarget
                                  Target = nsTarget
                                  Alias = None
                                  Tokens = l.Tokens }
                            )
                    | _ -> ()
            | ArchSpecAstNode.BlankLine _
            | ArchSpecAstNode.EndBlock _ -> ()
            | c when ArchSpecAst.isTrivia c -> ()
            | other -> body.Add other

        let bodyArr = body.ToArray()

        { Kind = actualKind
          Id = id
          Namespace = ns
          Imports = imports.ToArray()
          Body = bodyArr
          View = view bodyArr
          ModuleNode = m }

    /// Extract the <see cref="UnitEnvelope"/> of any unit in the syntax tree without knowing its kind in advance.
    let tryUnwrapAny (root: ArchSpecAstNode) : UnitEnvelope option =
        ArchSpecAst.descendants root
        |> Seq.tryPick (function
            | ArchSpecAstNode.ModuleDeclaration m ->
                let kind, id = directiveToKindAndId m.Directive
                Some(buildEnvelope m kind id)
            | _ -> None)

    /// Extract the typed <see cref="UnitEnvelope"/> of the expected unit kind from a parsed <see cref="ArchSpecAstNode"/> root.
    let unwrap (expectedKind: ArchSpecModuleKind) (root: ArchSpecAstNode) : UnitEnvelope =
        let expectedKeyword = ArchSpecModuleKind.toKeyword expectedKind

        match tryUnwrapAny root with
        | None ->
            raise (ArchSpecUnitHeaderException($"Module requires 'module {expectedKeyword} <id>'."))
        | Some env ->
            if kindMatches expectedKind env.Kind then
                env
            else
                raise (
                    ArchSpecUnitHeaderException(
                        $"Expected 'module {expectedKeyword} <id>', got 'module {ArchSpecModuleKind.toKeyword env.Kind} {env.Id}'.",
                        env.ModuleNode.Span.Start))

    /// Non-throwing variant of <see cref="unwrap"/> for speculative classification.
    let tryUnwrap (expectedKind: ArchSpecModuleKind) (root: ArchSpecAstNode) : UnitEnvelope option =
        try
            Some(unwrap expectedKind root)
        with _ ->
            None

    /// Parse any unit text of <paramref name="expectedKind"/> into its <see cref="UnitEnvelope"/> and project it via <paramref name="project"/>.
    let parseUnit (expectedKind: ArchSpecModuleKind) (project: UnitEnvelope -> 'T) (text: string) : 'T =
        if String.IsNullOrWhiteSpace text then
            invalidArg "text" $"{ArchSpecModuleKind.toKeyword expectedKind} module text is required."
        let tree = ArchSpecSurfaceSyntax.parse text
        let env = unwrap expectedKind tree.Root
        project env

    /// Read and parse a unit file on disk of <paramref name="expectedKind"/> via <paramref name="project"/>.
    let parseUnitFile (expectedKind: ArchSpecModuleKind) (project: UnitEnvelope -> 'T) (path: string) : 'T =
        if not (System.IO.File.Exists path) then
            raise (System.IO.FileNotFoundException($"{ArchSpecModuleKind.toKeyword expectedKind} file not found.", path))
        parseUnit expectedKind project (System.IO.File.ReadAllText path)
