namespace ArchSpec.Modeling.Parse.Syntax

open ArchSpec.Modeling.Parse.Lexing

/// Typed block / section keyword in ArchSpec surface syntax.
[<RequireQualifiedAccess>]
type ArchSpecBlockKeyword =
    | Grid
    | ToolbarChrome
    | FiltersChrome
    | OnClick
    | Card
    | Tab
    | Page
    | Phase
    | Group
    | Cards
    | Views
    | Filters
    | Filter
    | Diagram
    | View
    | Layout
    | Chrome
    | Click
    | Runtime
    | Configuration
    | Connect
    | Report
    | Extensions
    | Overrides
    | Datasource
    | Presentation
    | Data
    | Transform
    | Series
    | Inspect
    | Variables
    | Commands
    | Standalone
    | Toolbar
    | DiagramLibrary
    | Bind
    | Links
    | Link
    | Menu
    | Show
    | Type
    | Source
    | Transformer
    | Ports
    | Palette
    | Tooltip
    | Host
    | Surfaces
    | Defaults
    | Flow
    | Nest
    | Provider
    | VStack
    | HStack
    | Wide
    | Mid
    | Narrow
    | When
    | Table
    | Columns
    | Entry
    | ImportBlock
    | Other of name: string

module ArchSpecBlockKeyword =

    let tryOfName (name: string) =
        let keyword = name.ToLowerInvariant()

        match keyword with
        | "grid" -> Some ArchSpecBlockKeyword.Grid
        | "chrome" -> Some ArchSpecBlockKeyword.Chrome
        | "click" -> Some ArchSpecBlockKeyword.Click
        | "card" -> Some ArchSpecBlockKeyword.Card
        | "section" -> Some ArchSpecBlockKeyword.Tab
        | "page" -> Some ArchSpecBlockKeyword.Page
        | "phase" -> Some ArchSpecBlockKeyword.Phase
        | "group" -> Some ArchSpecBlockKeyword.Group
        | "cards" -> Some ArchSpecBlockKeyword.Cards
        | "views" -> Some ArchSpecBlockKeyword.Views
        | "filters" -> Some ArchSpecBlockKeyword.Filters
        | "filter" -> Some ArchSpecBlockKeyword.Filter
        | "diagram" -> Some ArchSpecBlockKeyword.Diagram
        | "view" -> Some ArchSpecBlockKeyword.View
        | "layout" -> Some ArchSpecBlockKeyword.Layout
        | "runtime" -> Some ArchSpecBlockKeyword.Runtime
        | "configuration" -> Some ArchSpecBlockKeyword.Configuration
        | "connect" -> Some ArchSpecBlockKeyword.Connect
        | "report" -> Some ArchSpecBlockKeyword.Report
        | "extensions" -> Some ArchSpecBlockKeyword.Extensions
        | "overrides" -> Some ArchSpecBlockKeyword.Overrides
        | "datasource" -> Some ArchSpecBlockKeyword.Datasource
        | "presentation" -> Some ArchSpecBlockKeyword.Presentation
        | "data" -> Some ArchSpecBlockKeyword.Data
        | "transform" -> Some ArchSpecBlockKeyword.Transform
        | "series" -> Some ArchSpecBlockKeyword.Series
        | "inspect" -> Some ArchSpecBlockKeyword.Inspect
        | "variables" -> Some ArchSpecBlockKeyword.Variables
        | "commands" -> Some ArchSpecBlockKeyword.Commands
        | "standalone" -> Some ArchSpecBlockKeyword.Standalone
        | "toolbar" -> Some ArchSpecBlockKeyword.Toolbar
        | "diagramlibrary" -> Some ArchSpecBlockKeyword.DiagramLibrary
        | "bind" -> Some ArchSpecBlockKeyword.Bind
        | "links" -> Some ArchSpecBlockKeyword.Links
        | "link" -> Some ArchSpecBlockKeyword.Link
        | "menu" -> Some ArchSpecBlockKeyword.Menu
        | "show" -> Some ArchSpecBlockKeyword.Show
        | "type" -> Some ArchSpecBlockKeyword.Type
        | "source" -> Some ArchSpecBlockKeyword.Source
        | "transformer" -> Some ArchSpecBlockKeyword.Transformer
        | "ports" -> Some ArchSpecBlockKeyword.Ports
        | "palette" -> Some ArchSpecBlockKeyword.Palette
        | "tooltip" -> Some ArchSpecBlockKeyword.Tooltip
        | "host" -> Some ArchSpecBlockKeyword.Host
        | "surfaces" -> Some ArchSpecBlockKeyword.Surfaces
        | "defaults" -> Some ArchSpecBlockKeyword.Defaults
        | "flow" -> Some ArchSpecBlockKeyword.Flow
        | "nest" -> Some ArchSpecBlockKeyword.Nest
        | "provider" -> Some ArchSpecBlockKeyword.Provider
        | "vstack" -> Some ArchSpecBlockKeyword.VStack
        | "hstack" -> Some ArchSpecBlockKeyword.HStack
        | "wide" -> Some ArchSpecBlockKeyword.Wide
        | "mid" -> Some ArchSpecBlockKeyword.Mid
        | "narrow" -> Some ArchSpecBlockKeyword.Narrow
        | "when" -> Some ArchSpecBlockKeyword.When
        | "table" -> Some ArchSpecBlockKeyword.Table
        | "columns" -> Some ArchSpecBlockKeyword.Columns
        | "bindings" | "phrases" | "command" | "hotkey" | "hotkeys" -> Some(ArchSpecBlockKeyword.Other name)
        | _ when ArchSpecKeywords.isDiagramKind keyword ->
            Some(ArchSpecBlockKeyword.Other name)
        | _ -> None

    /// Block keywords whose header line takes an identifier (`<kw> <id>`).
    let isNamedBlockKeyword (name: string) =
        match name.ToLowerInvariant() with
        | "card" | "section" | "page" | "phase" | "group" | "type" | "nest"
        | "source" | "transformer" | "flow" | "link" | "provider" | "command" | "hotkey" -> true
        | _ -> false

    let isDiagramContainer (keyword: ArchSpecBlockKeyword) =
        match keyword with
        | ArchSpecBlockKeyword.Tab
        | ArchSpecBlockKeyword.Card
        | ArchSpecBlockKeyword.Page
        | ArchSpecBlockKeyword.Phase
        | ArchSpecBlockKeyword.Group
        | ArchSpecBlockKeyword.Cards
        | ArchSpecBlockKeyword.Views
        | ArchSpecBlockKeyword.Layout
        | ArchSpecBlockKeyword.Chrome
        | ArchSpecBlockKeyword.Diagram
        | ArchSpecBlockKeyword.Filters
        | ArchSpecBlockKeyword.Grid
        | ArchSpecBlockKeyword.Source
        | ArchSpecBlockKeyword.Transformer
        | ArchSpecBlockKeyword.Flow
        | ArchSpecBlockKeyword.Nest
        | ArchSpecBlockKeyword.VStack
        | ArchSpecBlockKeyword.HStack
        | ArchSpecBlockKeyword.Wide
        | ArchSpecBlockKeyword.Mid
        | ArchSpecBlockKeyword.Narrow -> true
        | _ -> false

    let isFormField (keyword: ArchSpecBlockKeyword) =
        match keyword with
        | ArchSpecBlockKeyword.Data
        | ArchSpecBlockKeyword.Filter
        | ArchSpecBlockKeyword.Series
        | ArchSpecBlockKeyword.Datasource
        | ArchSpecBlockKeyword.Transform
        | ArchSpecBlockKeyword.Variables
        | ArchSpecBlockKeyword.Presentation
        | ArchSpecBlockKeyword.Connect
        | ArchSpecBlockKeyword.Runtime
        | ArchSpecBlockKeyword.Configuration
        | ArchSpecBlockKeyword.Report
        | ArchSpecBlockKeyword.Bind
        | ArchSpecBlockKeyword.Links
        | ArchSpecBlockKeyword.Link
        | ArchSpecBlockKeyword.Menu
        | ArchSpecBlockKeyword.Show
        | ArchSpecBlockKeyword.Type
        | ArchSpecBlockKeyword.Ports
        | ArchSpecBlockKeyword.Palette
        | ArchSpecBlockKeyword.Tooltip
        | ArchSpecBlockKeyword.Host
        | ArchSpecBlockKeyword.Surfaces
        | ArchSpecBlockKeyword.Defaults
        | ArchSpecBlockKeyword.Provider -> true
        | _ -> false

    let toEndName (keyword: ArchSpecBlockKeyword) =
        match keyword with
        | ArchSpecBlockKeyword.Grid -> "grid"
        | ArchSpecBlockKeyword.ToolbarChrome -> "chrome"
        | ArchSpecBlockKeyword.FiltersChrome -> "chrome"
        | ArchSpecBlockKeyword.OnClick -> "click"
        | ArchSpecBlockKeyword.Card -> "card"
        | ArchSpecBlockKeyword.Tab -> "section"
        | ArchSpecBlockKeyword.Page -> "page"
        | ArchSpecBlockKeyword.Phase -> "phase"
        | ArchSpecBlockKeyword.Group -> "group"
        | ArchSpecBlockKeyword.Cards -> "cards"
        | ArchSpecBlockKeyword.Views -> "views"
        | ArchSpecBlockKeyword.Filters -> "filters"
        | ArchSpecBlockKeyword.Filter -> "filter"
        | ArchSpecBlockKeyword.Diagram -> "diagram"
        | ArchSpecBlockKeyword.View -> "view"
        | ArchSpecBlockKeyword.Layout -> "layout"
        | ArchSpecBlockKeyword.Chrome -> "chrome"
        | ArchSpecBlockKeyword.Click -> "click"
        | ArchSpecBlockKeyword.Runtime -> "runtime"
        | ArchSpecBlockKeyword.Configuration -> "configuration"
        | ArchSpecBlockKeyword.Connect -> "connect"
        | ArchSpecBlockKeyword.Report -> "report"
        | ArchSpecBlockKeyword.Extensions -> "extensions"
        | ArchSpecBlockKeyword.Overrides -> "overrides"
        | ArchSpecBlockKeyword.Datasource -> "datasource"
        | ArchSpecBlockKeyword.Presentation -> "presentation"
        | ArchSpecBlockKeyword.Data -> "data"
        | ArchSpecBlockKeyword.Transform -> "transform"
        | ArchSpecBlockKeyword.Series -> "series"
        | ArchSpecBlockKeyword.Inspect -> "inspect"
        | ArchSpecBlockKeyword.Variables -> "variables"
        | ArchSpecBlockKeyword.Commands -> "commands"
        | ArchSpecBlockKeyword.Standalone -> "standalone"
        | ArchSpecBlockKeyword.Toolbar -> "toolbar"
        | ArchSpecBlockKeyword.DiagramLibrary -> "diagramlibrary"
        | ArchSpecBlockKeyword.Bind -> "bind"
        | ArchSpecBlockKeyword.Links -> "links"
        | ArchSpecBlockKeyword.Link -> "link"
        | ArchSpecBlockKeyword.Menu -> "menu"
        | ArchSpecBlockKeyword.Show -> "show"
        | ArchSpecBlockKeyword.Type -> "type"
        | ArchSpecBlockKeyword.Source -> "source"
        | ArchSpecBlockKeyword.Transformer -> "transformer"
        | ArchSpecBlockKeyword.Ports -> "ports"
        | ArchSpecBlockKeyword.Palette -> "palette"
        | ArchSpecBlockKeyword.Tooltip -> "tooltip"
        | ArchSpecBlockKeyword.Host -> "host"
        | ArchSpecBlockKeyword.Surfaces -> "surfaces"
        | ArchSpecBlockKeyword.Defaults -> "defaults"
        | ArchSpecBlockKeyword.Flow -> "flow"
        | ArchSpecBlockKeyword.Nest -> "nest"
        | ArchSpecBlockKeyword.Provider -> "provider"
        | ArchSpecBlockKeyword.VStack -> "vstack"
        | ArchSpecBlockKeyword.HStack -> "hstack"
        | ArchSpecBlockKeyword.Wide -> "wide"
        | ArchSpecBlockKeyword.Mid -> "mid"
        | ArchSpecBlockKeyword.Narrow -> "narrow"
        | ArchSpecBlockKeyword.When -> "when"
        | ArchSpecBlockKeyword.Table -> "table"
        | ArchSpecBlockKeyword.Columns -> "columns"
        | ArchSpecBlockKeyword.Entry -> "entry"
        | ArchSpecBlockKeyword.ImportBlock -> "import"
        | ArchSpecBlockKeyword.Other name -> name

/// First-class Roslyn-style keyword kind in ArchSpec syntax (SSOT for control words,
/// block openers, and clause directives).
[<RequireQualifiedAccess>]
type ArchSpecKeyword =
    | Module
    | End
    | From
    | Import
    | As
    | Scope
    | Namespace
    | Use
    | Default
    | Optional
    | Array
    | Input
    | Output
    | Stream
    | Scalar
    | Param
    | On
    | Goto
    | Place
    | Block of ArchSpecBlockKeyword

module ArchSpecKeyword =

    let tryParse (raw: string) : ArchSpecKeyword option =
        if System.String.IsNullOrWhiteSpace raw then
            None
        else
            match raw.Trim().ToLowerInvariant() with
            | "module" -> Some ArchSpecKeyword.Module
            | "end" -> Some ArchSpecKeyword.End
            | "from" -> Some ArchSpecKeyword.From
            | "import" -> Some ArchSpecKeyword.Import
            | "as" -> Some ArchSpecKeyword.As
            | "scope" -> Some ArchSpecKeyword.Scope
            | "namespace" -> Some ArchSpecKeyword.Namespace
            | "use" -> Some ArchSpecKeyword.Use
            | "default" -> Some ArchSpecKeyword.Default
            | "optional" -> Some ArchSpecKeyword.Optional
            | "array" -> Some ArchSpecKeyword.Array
            | "input" -> Some ArchSpecKeyword.Input
            | "output" -> Some ArchSpecKeyword.Output
            | "stream" -> Some ArchSpecKeyword.Stream
            | "scalar" -> Some ArchSpecKeyword.Scalar
            | "param" -> Some ArchSpecKeyword.Param
            | "on" -> Some ArchSpecKeyword.On
            | "goto" -> Some ArchSpecKeyword.Goto
            | "place" -> Some ArchSpecKeyword.Place
            | _ ->
                ArchSpecBlockKeyword.tryOfName raw
                |> Option.map ArchSpecKeyword.Block

    let isKeyword (raw: string) : bool =
        tryParse raw |> Option.isSome
