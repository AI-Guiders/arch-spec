namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.IO
open ArchSpec.Abstractions.Viewer
open ArchSpec.Abstractions.Visualization
open AIGuiders.UI.Layout
open AIGuiders.Platform.Modeling.Language.Parse
open AIGuiders.Platform.Modeling.Language.Parse.Core
open AIGuiders.Platform.Modeling.Language.Parse.Document
open AIGuiders.Platform.Modeling.Language.Parse.Lexing
open AIGuiders.Platform.Modeling.Language.Parse.Syntax

[<Sealed>]
type ArchboardFilterSpec(Id: string, Bind: string, Column: string, Label: string, Widget: string) =
    member _.Id = Id
    member _.Bind = Bind
    member _.Column = Column
    member _.Label = Label
    member _.Widget = Widget

[<Sealed>]
type ArchboardLayoutSlot(Id: string, Weight: int) =
    member _.Id = Id
    member _.Weight = Weight

[<Sealed>]
type ArchboardCardSpec
    (
        Id: string,
        Title: string,
        DiagramKind: string,
        Palette: string | null,
        InteractionId: string | null,
        Interactions: IReadOnlyList<ArchboardInteractionRule>
    ) =
    member _.Id = Id
    member _.Title = Title
    member _.DiagramKind = DiagramKind
    member _.Palette = Palette
    member _.InteractionId = InteractionId
    member _.Interactions = Interactions

[<Sealed>]
type ArchboardSpec
    (
        Id: string,
        Title: string,
        ToolbarItems: IReadOnlyList<string>,
        ToolbarSticky: StickyMode,
        Filters: IReadOnlyList<ArchboardFilterSpec>,
        LayoutSlots: IReadOnlyList<ArchboardLayoutSlot>,
        Cards: IReadOnlyList<ArchboardCardSpec>,
        InteractionsByModule: IReadOnlyDictionary<string, IReadOnlyList<ArchboardInteractionRule>>,
        SlotPlane: SlotPlane | null
    ) =
    member _.Id = Id
    member _.Title = Title
    member _.ToolbarItems = ToolbarItems
    member _.ToolbarSticky = ToolbarSticky
    member _.Filters = Filters
    member _.LayoutSlots = LayoutSlots
    member _.Cards = Cards
    member _.InteractionsByModule = InteractionsByModule
    member _.SlotPlane = SlotPlane

[<Sealed>]
type HostShellSpec(Id: string, ShellSlots: IReadOnlyList<ViewerShellSlot>) =
    member _.Id = Id
    member _.ShellSlots = ShellSlots

[<AbstractClass; Sealed>]
type ArchboardCompiler =

    static let readEmbeddedResource (logicalName: string) =
        let asm = typeof<ArchboardSpec>.Assembly
        use stream = asm.GetManifestResourceStream(logicalName)
        if isNull stream then
            raise (FileNotFoundException($"Embedded stdlib unit not found: '{logicalName}'.", logicalName))
        use reader = new StreamReader(stream)
        reader.ReadToEnd()

    static let parseGridSlots (members: SurfaceAstNode[]) : IReadOnlyList<ArchboardLayoutSlot> =
        let slots = ResizeArray<ArchboardLayoutSlot>()
        let view = UnitGrammar.view members
        for node in view.CustomNodes do
            match node.Payload with
            | :? GridRowPayload as row when not row.IsRuler ->
                for cell in row.Cells do
                    if not cell.IsEmpty then
                        slots.Add(ArchboardLayoutSlot(cell.Id, defaultArg cell.Weight 1))
            | _ -> ()
        slots

    static let parseFilterMembers (members: SurfaceAstNode[]) : IReadOnlyList<ArchboardFilterSpec> =
        let list = ResizeArray<ArchboardFilterSpec>()
        let decl: Construct.Declaration<ArchboardFilterSpec> =
            { Name = "filters"
              Vocabulary = [ "id"; "bind"; "column"; "label"; "widget" ]
              CellsToRow =
                fun m ->
                    let id = PipeTable.unquote(Construct.requireCell m "filters" "<filter>" "id").Trim()
                    let bind =
                        match Construct.tryCell m "bind" with
                        | Some b -> PipeTable.unquote(b).Trim()
                        | None -> "field"
                    let col =
                        match Construct.tryCell m "column" with
                        | Some c -> PipeTable.unquote(c).Trim()
                        | None -> id
                    let label =
                        match Construct.tryCell m "label" with
                        | Some l -> PipeTable.unquote(l).Trim()
                        | None -> id
                    let widget =
                        match Construct.tryCell m "widget" with
                        | Some w -> PipeTable.unquote(w).Trim()
                        | None -> "combobox"
                    ArchboardFilterSpec(id, bind, col, label, widget)
              ConstructRow = list.Add }

        Construct.projectAst decl (Some "filter") "id" members
        list

    static let parseInteractionMembers (members: SurfaceAstNode[]) : IReadOnlyList<ArchboardInteractionRule> =
        let list = ResizeArray<ArchboardInteractionRule>()
        let decl: Construct.Declaration<ArchboardInteractionRule> =
            { Name = "interaction"
              Vocabulary = [ "trigger"; "target"; "action" ]
              CellsToRow =
                fun m ->
                    let trigger = PipeTable.unquote(Construct.requireCell m "interaction" "<interaction>" "trigger").Trim()
                    let target =
                        match Construct.tryCell m "target" with
                        | Some t -> PipeTable.unquote(t).Trim()
                        | None -> "node"
                    let action = PipeTable.unquote(Construct.requireCell m "interaction" "<interaction>" "action").Trim()
                    ArchboardInteractionRule(trigger, target, action)
              ConstructRow = list.Add }

        Construct.projectAst decl None "trigger" members
        list

    static let parseCard
        (blk: BlockDeclarationSyntax)
        (interactionsByModule: IReadOnlyDictionary<string, IReadOnlyList<ArchboardInteractionRule>>)
        =
        let id = defaultArg blk.Opener.Identifier "card"
        let title =
            SurfaceAst.tryTitle (SurfaceAstNode.BlockDeclaration blk)
            |> Option.defaultValue id
        let mutable diagramKind = "mermaid"
        let mutable palette: string | null = null
        let mutable interactionId: string | null = null
        let inlineInteractions = ResizeArray<ArchboardInteractionRule>()

        let view = UnitGrammar.view blk.Members
        for clause in view.Clauses do
            match clause.Kind with
            | ClauseKind.UseClause(kind, target) when String.Equals(kind, "interaction", StringComparison.OrdinalIgnoreCase) ->
                interactionId <- target
            | _ -> ()

        for sub in view.Blocks do
            let skw = sub.Opener.Keyword.Trim().ToLowerInvariant()
            match skw with
            | "mermaid" | "table" | "number" | "gantt" ->
                diagramKind <- skw
                let sView = UnitGrammar.view sub.Members
                for p in sView.Properties do
                    if String.Equals(p.Key, "palette", StringComparison.OrdinalIgnoreCase) then
                        palette <- PipeTable.unquote(p.ValueText).Trim()
            | "click" ->
                inlineInteractions.AddRange(parseInteractionMembers sub.Members)
            | _ -> ()

        let resolvedInteractions: IReadOnlyList<ArchboardInteractionRule> =
            if inlineInteractions.Count > 0 then
                inlineInteractions
            elif not (String.IsNullOrWhiteSpace(interactionId)) then
                match interactionsByModule.TryGetValue(interactionId) with
                | true, bound -> bound
                | false, _ -> Array.empty
            else
                Array.empty

        ArchboardCardSpec(id, title, diagramKind, palette, interactionId, resolvedInteractions)

    static let projectArchboard
        (env: UnitGrammar.UnitEnvelope)
        (interactionsByModule: IReadOnlyDictionary<string, IReadOnlyList<ArchboardInteractionRule>>)
        =
        let mutable title = env.Id
        for prop in env.View.Properties do
            if String.Equals(prop.Key, "title", StringComparison.OrdinalIgnoreCase) then
                title <- PipeTable.unquote(prop.ValueText).Trim()

        let toolbarItems = ResizeArray<string>()
        let mutable toolbarSticky = StickyMode.None
        let filters = ResizeArray<ArchboardFilterSpec>()
        let layoutSlots = ResizeArray<ArchboardLayoutSlot>()
        let cards = ResizeArray<ArchboardCardSpec>()

        for blk in env.View.Blocks do
            match blk.Opener.Keyword.Trim().ToLowerInvariant() with
            | "toolbar" ->
                let toolbarView = UnitGrammar.view blk.Members
                for prop in toolbarView.Properties do
                    if String.Equals(prop.Key, "sticky", StringComparison.OrdinalIgnoreCase) then
                        toolbarSticky <-
                            match PipeTable.unquote(prop.ValueText).Trim().ToLowerInvariant() with
                            | "line" | "true" | "yes" | "1" -> StickyMode.Line
                            | "card" -> StickyMode.Card
                            | _ -> StickyMode.None
                for slot in parseGridSlots blk.Members do
                    toolbarItems.Add(slot.Id)
            | "filters" ->
                filters.AddRange(parseFilterMembers blk.Members)
            | "layout" ->
                layoutSlots.AddRange(parseGridSlots blk.Members)
            | "card" ->
                cards.Add(parseCard blk interactionsByModule)
            | _ -> ()

        let slotPlane =
            SlotPlaneBuilder.fromWeightedRow
                env.Id
                12
                (layoutSlots
                 |> Seq.map (fun s ->
                     let kind =
                         if cards |> Seq.exists (fun c -> String.Equals(c.Id, s.Id, StringComparison.OrdinalIgnoreCase)) then
                             "card"
                         else
                             "sidebar"
                     s.Id, kind, s.Weight))

        ArchboardSpec(env.Id, title, toolbarItems, toolbarSticky, filters, layoutSlots, cards, interactionsByModule, slotPlane)

    static let parseShellSlots (members: SurfaceAstNode[]) : IReadOnlyList<ViewerShellSlot> =
        let slots = ResizeArray<ViewerShellSlot>()
        let view = UnitGrammar.view members
        let mutable rowIdx = 0
        for node in view.CustomNodes do
            match node.Payload with
            | :? GridRowPayload as row when not row.IsRuler ->
                let mutable colIdx = 0
                for cell in row.Cells do
                    let slotId =
                        if cell.IsEmpty || cell.Id = "." then "."
                        else cell.Id
                    slots.Add(ViewerShellSlot(slotId, rowIdx, colIdx, defaultArg cell.Weight 1))
                    colIdx <- colIdx + 1
                rowIdx <- rowIdx + 1
            | _ -> ()
        slots

    static member FromCompilation(result: CompilationResult) =
        if isNull (box result) then
            nullArg (nameof result)

        let interactionsByModule = Dictionary<string, IReadOnlyList<ArchboardInteractionRule>>(StringComparer.OrdinalIgnoreCase)

        for unit in result.Units do
            match unit.Kind, unit.Envelope with
            | Some kind, Some env when String.Equals(kind, "interaction", StringComparison.OrdinalIgnoreCase) ->
                interactionsByModule[env.Id] <- parseInteractionMembers env.Body
            | _ -> ()

        let archboardOpt =
            result.Units
            |> Seq.tryPick (fun unit ->
                match unit.Kind, unit.Envelope with
                | Some kind, Some env when String.Equals(kind, "archboard", StringComparison.OrdinalIgnoreCase) ->
                    Some(projectArchboard env interactionsByModule)
                | _ -> None)

        match archboardOpt with
        | Some board -> board
        | None -> invalidOp "No 'module archboard' found in compilation result."

    static member LoadEmbeddedPortal(compiler: IArchitectureSpecCompiler) =
        if isNull (box compiler) then
            nullArg (nameof compiler)

        let alphabet = compiler.LoadLanguage()
        let opts = { LanguageCompileOptions.defaultFor alphabet with IncludeStdlib = false }

        let interactionText = readEmbeddedResource "stdlib/interactions/arch_default.as"
        let portalText = readEmbeddedResource "stdlib/archboard/portal.as"

        let files =
            [| "stdlib/interactions/arch_default.as", interactionText
               "stdlib/archboard/portal.as", portalText |]

        let result = LanguageCompiler.compileInMemory alphabet UnitProjectorRegistry.core opts files
        let errors =
            result.Diagnostics
            |> Seq.filter (fun d -> d.Diagnostic.Severity = LanguageDiagnosticSeverity.Error)
            |> Seq.map (fun d -> $"{d.Path}: {d.Diagnostic.Message}")
            |> Seq.toArray

        if errors.Length > 0 then
            invalidOp ("Failed to compile embedded archboard portal: " + String.Join("; ", errors))

        ArchboardCompiler.FromCompilation(result)

    static member LoadEmbeddedHost(compiler: IArchitectureSpecCompiler) =
        if isNull (box compiler) then
            nullArg (nameof compiler)

        let alphabet = compiler.LoadLanguage()
        let opts = { LanguageCompileOptions.defaultFor alphabet with IncludeStdlib = false }
        let hostText = readEmbeddedResource "stdlib/archboard/host.as"
        let files = [| "stdlib/archboard/host.as", hostText |]
        let result = LanguageCompiler.compileInMemory alphabet UnitProjectorRegistry.core opts files
        let errors =
            result.Diagnostics
            |> Seq.filter (fun d -> d.Diagnostic.Severity = LanguageDiagnosticSeverity.Error)
            |> Seq.map (fun d -> $"{d.Path}: {d.Diagnostic.Message}")
            |> Seq.toArray

        if errors.Length > 0 then
            invalidOp ("Failed to compile embedded host shell: " + String.Join("; ", errors))

        let hostOpt =
            result.Units
            |> Seq.tryPick (fun unit ->
                match unit.Kind, unit.Envelope with
                | Some kind, Some env when String.Equals(kind, "host", StringComparison.OrdinalIgnoreCase) ->
                    let slots = ResizeArray<ViewerShellSlot>()
                    for blk in env.View.Blocks do
                        if String.Equals(blk.Opener.Keyword.Trim(), "layout", StringComparison.OrdinalIgnoreCase) then
                            slots.AddRange(parseShellSlots blk.Members)
                    Some(HostShellSpec(env.Id, slots))
                | _ -> None)

        match hostOpt with
        | Some spec -> spec
        | None -> invalidOp "No 'module host' found in stdlib/archboard/host.as."
