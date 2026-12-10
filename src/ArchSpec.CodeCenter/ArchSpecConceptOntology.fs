namespace ArchSpec.CodeCenter

open AIGuiders.Platform.Modeling.Core.Identity
open ArchSpec.Modeling.Parse.Syntax

/// Planet tiers over the shared AST (GUIDERS-ADR-0067 §2).
[<RequireQualifiedAccess>]
type ArchSpecProjectionRole =
    | Outline
    | Diagram
    | FormField

[<RequireQualifiedAccess>]
type ArchSpecConceptKind =
    | CompilationUnit
    | DashboardModule of identifier: string
    | TabModule of identifier: string
    | UnitModule of kind: ArchSpecModuleKind * identifier: string
    | ImportDeclaration of keyword: string * target: string
    | Block of keyword: ArchSpecBlockKeyword * identifier: string option
    | CardReference of cardId: string
    | TypeField of fieldName: string
    | Property of key: string
    | Port of portName: string
    | FlowLink of fromNode: string * toNode: string
    | Clause of kind: ClauseKind
    | GridRow
    | TableRow of kind: TableRowKind

[<RequireQualifiedAccess>]
type ArchSpecConceptEdgeKind =
    | Contains

/// Semantic tier attached to an AST concept node.
type ArchSpecConceptTier =
    { Id: NodeId
      Kind: ArchSpecConceptKind
      Span: TextSpan
      Title: string option
      ProjectionRole: ArchSpecProjectionRole }

type ArchSpecConceptEdge =
    { ParentId: NodeId
      ChildId: NodeId
      Kind: ArchSpecConceptEdgeKind }

/// AST + planet tiers (same node ids end-to-end).
type ArchSpecConceptGraph =
    { Tree: ParseTree
      RootId: NodeId
      Tiers: Map<NodeId, ArchSpecConceptTier>
      Edges: ArchSpecConceptEdge list }

type ProfileLawDiagnostic =
    { Code: string
      Message: string
      Start: int
      Length: int
      Severity: string }

module ArchSpecConceptOntology =

    let projectionRole (kind: ArchSpecConceptKind) =
        match kind with
        | ArchSpecConceptKind.CompilationUnit -> ArchSpecProjectionRole.Outline
        | ArchSpecConceptKind.UnitModule _
        | ArchSpecConceptKind.ImportDeclaration _ -> ArchSpecProjectionRole.Outline
        | ArchSpecConceptKind.DashboardModule _
        | ArchSpecConceptKind.TabModule _
        | ArchSpecConceptKind.CardReference _ -> ArchSpecProjectionRole.Diagram
        | ArchSpecConceptKind.TypeField _
        | ArchSpecConceptKind.Property _ -> ArchSpecProjectionRole.FormField
        | ArchSpecConceptKind.FlowLink _ -> ArchSpecProjectionRole.Diagram
        | ArchSpecConceptKind.Port _
        | ArchSpecConceptKind.Clause _
        | ArchSpecConceptKind.TableRow _ -> ArchSpecProjectionRole.FormField
        | ArchSpecConceptKind.GridRow -> ArchSpecProjectionRole.Diagram
        | ArchSpecConceptKind.Block(keyword, _) ->
            if ArchSpecBlockKeyword.isDiagramContainer keyword then
                ArchSpecProjectionRole.Diagram
            elif ArchSpecBlockKeyword.isFormField keyword then
                ArchSpecProjectionRole.FormField
            else
                ArchSpecProjectionRole.Outline

    let kindFromAst (node: ArchSpecAstNode) =
        match node with
        | ArchSpecAstNode.CompilationUnit _ -> ArchSpecConceptKind.CompilationUnit
        | ArchSpecAstNode.ModuleDeclaration n ->
            match n.Directive with
            | ArchSpecModuleDirective.Dashboard id -> ArchSpecConceptKind.DashboardModule id
            | ArchSpecModuleDirective.Tab id -> ArchSpecConceptKind.TabModule id
            | ArchSpecModuleDirective.Module(kind, id) -> ArchSpecConceptKind.UnitModule(kind, id)
        | ArchSpecAstNode.ImportDeclaration n ->
            ArchSpecConceptKind.ImportDeclaration(n.Keyword, n.Target)
        | ArchSpecAstNode.BlockDeclaration n ->
            match n.Opener with
            | ArchSpecBlockOpener.Named(keyword, identifier) -> ArchSpecConceptKind.Block(keyword, Some identifier)
            | ArchSpecBlockOpener.Anonymous keyword -> ArchSpecConceptKind.Block(keyword, None)
        | ArchSpecAstNode.CardReference n -> ArchSpecConceptKind.CardReference n.CardId
        | ArchSpecAstNode.TypeFieldDeclaration n -> ArchSpecConceptKind.TypeField n.FieldName
        | ArchSpecAstNode.PropertyAssignment n -> ArchSpecConceptKind.Property n.Key
        | ArchSpecAstNode.PortDeclaration n -> ArchSpecConceptKind.Port n.PortName
        | ArchSpecAstNode.FlowLinkDeclaration n -> ArchSpecConceptKind.FlowLink(n.FromNode, n.ToNode)
        | ArchSpecAstNode.ClauseDeclaration n -> ArchSpecConceptKind.Clause n.Kind
        | ArchSpecAstNode.GridRowDeclaration _ -> ArchSpecConceptKind.GridRow
        | ArchSpecAstNode.TableRowDeclaration n -> ArchSpecConceptKind.TableRow n.Kind
        | _ -> failwith "not a concept-bearing AST node"

    let clauseCaption (kind: ClauseKind) =
        match kind with
        | ClauseKind.NamespaceClause ns -> $"namespace {ns}"
        | ClauseKind.ScopeClause s -> $"scope {s}"
        | ClauseKind.UseProviderClause p -> $"use provider {p}"
        | ClauseKind.UsePresetClause t -> $"use {t}"
        | ClauseKind.UseClause(k, t) -> $"use {k} {t}"
        | ClauseKind.FromClause _ -> "from"
        | ClauseKind.DefaultPortClause(dir, port) -> $"default {dir} {port}"
        | ClauseKind.DirectiveClause(kw, _) -> kw

    let outlineCaption (kind: ArchSpecConceptKind) =
        match kind with
        | ArchSpecConceptKind.CompilationUnit -> "unit"
        | ArchSpecConceptKind.DashboardModule id -> $"module dashboard {id}"
        | ArchSpecConceptKind.TabModule id -> $"module tab {id}"
        | ArchSpecConceptKind.UnitModule(kind, id) -> $"module {ArchSpecModuleKind.toKeyword kind} {id}"
        | ArchSpecConceptKind.ImportDeclaration(keyword, target) -> $"{keyword} {target}"
        | ArchSpecConceptKind.Block(keyword, Some identifier) ->
            $"{ArchSpecBlockKeyword.toEndName keyword} {identifier}"
        | ArchSpecConceptKind.Block(keyword, None) -> ArchSpecBlockKeyword.toEndName keyword
        | ArchSpecConceptKind.CardReference cardId -> $"card {cardId}"
        | ArchSpecConceptKind.TypeField fieldName -> $"field {fieldName}"
        | ArchSpecConceptKind.Property key -> $"property {key}"
        | ArchSpecConceptKind.Port portName -> $"port {portName}"
        | ArchSpecConceptKind.FlowLink(fromNode, toNode) -> $"{fromNode} -> {toNode}"
        | ArchSpecConceptKind.Clause clauseKind -> clauseCaption clauseKind
        | ArchSpecConceptKind.GridRow -> "grid row"
        | ArchSpecConceptKind.TableRow rowKind ->
            match rowKind with
            | TableRowKind.Header cols ->
                let joined = System.String.Join(", ", cols)
                $"table header ({joined})"
            | TableRowKind.Separator -> "table separator"
            | TableRowKind.Filter f -> $"filter {f.Id}"
            | TableRowKind.Link l -> $"link {l.Id}"
            | TableRowKind.When w -> $"when {w.State}"
            | TableRowKind.Click c -> $"click {c.Source}"
            | TableRowKind.Column c -> $"column {c.Id}"
            | TableRowKind.CatalogEntry e -> $"entry {e.Id}"
            | TableRowKind.Generic _ -> "table row"

    let treeCaption (tier: ArchSpecConceptTier) =
        match tier.Title with
        | Some title -> title
        | None -> outlineCaption tier.Kind

    let tryIdentifier (kind: ArchSpecConceptKind) : string option =
        match kind with
        | ArchSpecConceptKind.DashboardModule id
        | ArchSpecConceptKind.TabModule id
        | ArchSpecConceptKind.UnitModule(_, id) -> Some id
        | ArchSpecConceptKind.Block(_, Some id) -> Some id
        | ArchSpecConceptKind.CardReference id -> Some id
        | ArchSpecConceptKind.TypeField id -> Some id
        | ArchSpecConceptKind.Port id -> Some id
        | ArchSpecConceptKind.TableRow(TableRowKind.Filter f) -> Some f.Id
        | _ -> None

    let kindKeyword (kind: ArchSpecConceptKind) : string =
        match kind with
        | ArchSpecConceptKind.CompilationUnit -> "unit"
        | ArchSpecConceptKind.DashboardModule _ -> "dashboard"
        | ArchSpecConceptKind.TabModule _ -> "section"
        | ArchSpecConceptKind.UnitModule(k, _) -> ArchSpecModuleKind.toKeyword k
        | ArchSpecConceptKind.ImportDeclaration(kw, _) -> kw
        | ArchSpecConceptKind.Block(kw, _) -> ArchSpecBlockKeyword.toEndName kw
        | ArchSpecConceptKind.CardReference _ -> "card"
        | ArchSpecConceptKind.TypeField _ -> "field"
        | ArchSpecConceptKind.Property _ -> "property"
        | ArchSpecConceptKind.Port _ -> "port"
        | ArchSpecConceptKind.FlowLink _ -> "flow"
        | ArchSpecConceptKind.Clause _ -> "clause"
        | ArchSpecConceptKind.GridRow -> "layout"
        | ArchSpecConceptKind.TableRow(TableRowKind.Filter _) -> "filter"
        | ArchSpecConceptKind.TableRow _ -> "table"
