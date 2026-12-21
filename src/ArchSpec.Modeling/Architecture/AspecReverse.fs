namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.Linq
open AIGuiders.Platform.Modeling.Core.Identity
open AIGuiders.Platform.Modeling.Language.Parse.Core
open AIGuiders.Platform.Modeling.Language.Parse.Formatting
open AIGuiders.Platform.Modeling.Language.Parse.Lexing
open AIGuiders.Platform.Modeling.Language.Parse.Syntax

[<Sealed>]
type ReverseProjectItem(Name: string, RelativePath: string) =
    member _.Name = Name
    member _.RelativePath = RelativePath

[<Sealed>]
type ReverseProjectEdge(FromProject: string, ToProject: string) =
    member _.FromProject = FromProject
    member _.ToProject = ToProject

[<Sealed>]
type SolutionTopologySnapshot(Projects: IReadOnlyList<ReverseProjectItem>, Edges: IReadOnlyList<ReverseProjectEdge>) =
    member _.Projects = Projects
    member _.Edges = Edges

type ISolutionTopologySource =
    abstract Load: slnxPath: string -> SolutionTopologySnapshot

[<Sealed>]
type AspecGeneratedFile(RelativePath: string, Content: string) =
    member _.RelativePath = RelativePath
    member _.Content = Content

[<Sealed>]
type AspecProjectPlan(ProjectName: string, RootNamespace: string, Files: IReadOnlyList<AspecGeneratedFile>) =
    member _.ProjectName = ProjectName
    member _.RootNamespace = RootNamespace
    member _.Files = Files

type IAspecReversePlanner =
    abstract BuildFromSolution:
        alphabet: LanguageAlphabet *
        projectName: string *
        rootNamespace: string *
        projects: IReadOnlyList<ReverseProjectItem> *
        edges: IReadOnlyList<ReverseProjectEdge> -> AspecProjectPlan

[<Sealed>]
type AspecReversePlanner() =

    static let sanitizeIdentifier (raw: string) =
        let chars = raw |> Seq.map (fun c -> if Char.IsLetterOrDigit(c) || c = '_' then c else '_') |> Seq.toArray
        System.String(chars).ToLowerInvariant()

    static let isUnderSourceTree (relPath: string) =
        let norm = relPath.Replace('\\', '/').TrimStart('/')
        norm.StartsWith("src/", StringComparison.OrdinalIgnoreCase)
        || norm.StartsWith("plugins/", StringComparison.OrdinalIgnoreCase)
        || norm.StartsWith("connectors/", StringComparison.OrdinalIgnoreCase)
        || norm.StartsWith("publishing/", StringComparison.OrdinalIgnoreCase)

    static let detectCommonNamespacePrefix (names: seq<string>) =
        let splitNames =
            names
            |> Seq.map (fun n -> n.Split('.', StringSplitOptions.RemoveEmptyEntries))
            |> Seq.filter (fun parts -> parts.Length >= 3)
            |> Seq.toArray
        if splitNames.Length = 0 then
            ""
        else
            let first = splitNames[0]
            let mutable prefixLen = 0
            let mutable i = 0
            let mutable keepGoing = true
            while i < first.Length - 1 && keepGoing do
                let seg = first[i]
                if splitNames |> Array.forall (fun parts -> parts.Length > i + 1 && StringComparer.OrdinalIgnoreCase.Equals(parts[i], seg)) then
                    prefixLen <- i + 1
                    i <- i + 1
                else
                    keepGoing <- false
            if prefixLen > 0 then String.Join('.', first |> Array.take prefixLen) + "." else ""

    static let classifyProject (projectName: string) (commonPrefix: string) =
        let hasPrefix =
            not (String.IsNullOrEmpty(commonPrefix))
            && projectName.StartsWith(commonPrefix, StringComparison.OrdinalIgnoreCase)
        let trimmed = if hasPrefix then projectName.Substring(commonPrefix.Length) else projectName
        let activePrefix = if hasPrefix then commonPrefix else ""

        let parts = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries)
        let family = if parts.Length > 0 then parts[0] else trimmed

        if parts.Length >= 2 then
            let sub = parts[1]
            let layerName = sanitizeIdentifier $"{family}_{sub}"
            let baseName = $"{activePrefix}{family}.{sub}"
            let pattern = if parts.Length = 2 then baseName else $"{baseName}.*"
            family, LayerId(layerName), pattern
        else
            family, LayerId(sanitizeIdentifier family), $"{activePrefix}{family}"

    static let collectLayerEdges
        (edges: IReadOnlyList<ReverseProjectEdge>)
        (layerByProject: Dictionary<string, string * LayerId * string>)
        =
        let layerEdges = HashSet<struct (LayerId * LayerId)>()
        for edge in edges do
            match layerByProject.TryGetValue(edge.FromProject), layerByProject.TryGetValue(edge.ToProject) with
            | (true, (_, fromLayer, _)), (true, (_, toLayer, _)) when not (fromLayer.Equals(toLayer)) ->
                layerEdges.Add(struct (fromLayer, toLayer)) |> ignore
            | _ -> ()
        layerEdges

    static let resolveFirstExtension (exts: string list) (fallback: string) =
        match exts |> List.tryFind (not << String.IsNullOrWhiteSpace) with
        | None -> fallback
        | Some head ->
            let trimmed = head.Trim()
            if trimmed.StartsWith('.') then trimmed else "." + trimmed

    static let resolveConsumerUnitKinds (alphabet: LanguageAlphabet) =
        let consumer =
            alphabet.Units.Entries
            |> Seq.tryPick (fun e ->
                if e.Role = UnitManifestRole.Consumer then
                    match e.ImportKeyword with
                    | Some imp when not (String.IsNullOrWhiteSpace(imp)) -> Some(e.UnitKeyword, imp)
                    | _ -> None
                else
                    None)
        match consumer with
        | Some pair -> pair
        | None ->
            alphabet.Units.Entries
            |> Seq.tryPick (fun e ->
                match e.ImportKeyword with
                | Some imp when not (String.IsNullOrWhiteSpace(imp)) -> Some(e.UnitKeyword, imp)
                | _ -> None)
            |> Option.defaultValue ("architecture", "architectures")

    static let resolveRootUnitKind (alphabet: LanguageAlphabet) =
        alphabet.Units.Entries
        |> Seq.tryFind (fun e -> e.Role = UnitManifestRole.Root)
        |> Option.map (fun e -> e.UnitKeyword)
        |> Option.defaultValue "system"

    static let printUnit (nextId: unit -> Identity<SyntaxNode, NumericId>) (members: SurfaceAstNode[]) =
        AstPrinter.print (AstPrinter.synthesizeCompilationUnit nextId members) FormatOptions.defaultOptions

    member _.BuildFromSolution
        (
            alphabet: LanguageAlphabet,
            projectName: string,
            rootNamespace: string,
            projects: IReadOnlyList<ReverseProjectItem>,
            edges: IReadOnlyList<ReverseProjectEdge>
        ) : AspecProjectPlan =
        if isNull (box alphabet) then nullArg (nameof alphabet)

        let srcProjects =
            let filtered = projects |> Seq.filter (fun p -> isUnderSourceTree p.RelativePath) |> Seq.toArray
            if filtered.Length = 0 then projects |> Seq.toArray else filtered

        let commonPrefix = detectCommonNamespacePrefix (srcProjects |> Seq.map (fun p -> p.Name))
        let layerByProject = Dictionary<string, string * LayerId * string>(StringComparer.OrdinalIgnoreCase)

        for proj in srcProjects do
            layerByProject[proj.Name] <- classifyProject proj.Name commonPrefix

        let families =
            layerByProject.Values
            |> Seq.groupBy (fun (fam, _, _) -> fam)
            |> Seq.sortBy (fun (fam, _) -> fam.ToLowerInvariant())
            |> Seq.toArray

        let layerEdges = collectLayerEdges edges layerByProject
        let unitExt = resolveFirstExtension alphabet.UnitFileExtensions ".as"
        let projExt = resolveFirstExtension alphabet.ProjectFileExtensions ".asproj"
        let archKind, importKind = resolveConsumerUnitKinds alphabet
        let systemKind = resolveRootUnitKind alphabet

        let mutable counter = 0L
        let nextId () =
            counter <- counter + 1L
            Identity(NumericId.ofCounter counter)

        let safeProjId = sanitizeIdentifier projectName
        let files = ResizeArray<AspecGeneratedFile>()

        let projMod =
            AstPrinter.synthesizeModule
                alphabet
                nextId
                "project"
                safeProjId
                [| AstPrinter.synthesizeNamespace alphabet nextId rootNamespace
                   AstPrinter.synthesizeBlankLine nextId
                   AstPrinter.synthesizeBracketListProperty nextId "source_roots" [| "." |] true |]
        files.Add(AspecGeneratedFile($"{safeProjId}{projExt}", printUnit nextId [| projMod |]))

        let allLayerIds = ResizeArray<LayerId>()
        let importedUnits = ResizeArray<string>()

        for famKey, famItems in families do
            let famNs = $"{rootNamespace}.Layers.{famKey}"
            importedUnits.Add(famNs)
            let famSlug = sanitizeIdentifier famKey
            let unitName = $"{safeProjId}.layers.{famSlug}"
            let headers = [| "id"; "pattern" |]

            let layerMembers = ResizeArray<SurfaceAstNode>()
            layerMembers.Add(
                AstPrinter.synthesizeBlock
                    alphabet
                    nextId
                    (BlockOpener.Anonymous "with")
                    [| AstPrinter.synthesizeIdentProperty nextId "kind" "assembly" |]
                    true)
            layerMembers.Add(AstPrinter.synthesizeBlankLine nextId)
            layerMembers.Add(AstPrinter.synthesizeTableHeader nextId headers)

            let byLayer =
                famItems
                |> Seq.groupBy (fun (_, lid, _) -> lid)
                |> Seq.sortBy (fun (lid, _) -> lid.Value.ToLowerInvariant())

            for lid, items in byLayer do
                allLayerIds.Add(lid)
                let patterns =
                    String.Join(
                        ", ",
                        items
                        |> Seq.map (fun (_, _, pat) -> pat)
                        |> Seq.distinctBy (fun p -> p.ToLowerInvariant())
                        |> Seq.sortBy (fun p -> p.ToLowerInvariant()))
                layerMembers.Add(AstPrinter.synthesizeTableRow nextId headers [| lid.Value; patterns |])

            let layersBlock =
                AstPrinter.synthesizeBlock
                    alphabet
                    nextId
                    (BlockOpener.Anonymous "layers")
                    (layerMembers.ToArray())
                    true

            let modNode =
                AstPrinter.synthesizeModule
                    alphabet
                    nextId
                    archKind
                    unitName
                    [| AstPrinter.synthesizeNamespace alphabet nextId famNs
                       AstPrinter.synthesizeBlankLine nextId
                       layersBlock
                       AstPrinter.synthesizeEndBlock alphabet nextId archKind None |]

            files.Add(
                AspecGeneratedFile(
                    $"layers/{famSlug}{unitExt}",
                    printUnit nextId [| AstPrinter.synthesizeDocComment nextId $"Слой семейства {famKey} (сгенерировано reverse из решения)."; modNode |]))

        let boundariesNs = $"{rootNamespace}.Boundaries"
        importedUnits.Add(boundariesNs)
        let bHeaders = [| "id"; "kind"; "pattern" |]
        let bBlock =
            AstPrinter.synthesizeBlock
                alphabet
                nextId
                (BlockOpener.Anonymous "layers")
                [| AstPrinter.synthesizeTableHeader nextId bHeaders
                   AstPrinter.synthesizeTableRow nextId bHeaders [| "ui_extern"; "external"; "Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.*" |]
                   AstPrinter.synthesizeTableRow nextId bHeaders [| "fs_io"; "api"; "System.IO.File, System.IO.Directory" |] |]
                true
        let bMod =
            AstPrinter.synthesizeModule
                alphabet
                nextId
                archKind
                $"{safeProjId}.boundaries"
                [| AstPrinter.synthesizeNamespace alphabet nextId boundariesNs
                   AstPrinter.synthesizeBlankLine nextId
                   bBlock
                   AstPrinter.synthesizeEndBlock alphabet nextId archKind None |]
        files.Add(
            AspecGeneratedFile(
                $"boundaries{unitExt}",
                printUnit nextId [| AstPrinter.synthesizeDocComment nextId "Внешние границы и запрещённые системные API."; bMod |]))

        let topMembers = ResizeArray<SurfaceAstNode>()
        topMembers.Add(AstPrinter.synthesizeNamespace alphabet nextId rootNamespace)
        for impNs in importedUnits do
            topMembers.Add(AstPrinter.synthesizeImport alphabet nextId (Some importKind) impNs None)
        topMembers.Add(AstPrinter.synthesizeBlankLine nextId)

        if layerEdges.Count > 0 then
            let flows =
                layerEdges
                |> Seq.sortBy (fun struct (f, t) -> f.Value.ToLowerInvariant(), t.Value.ToLowerInvariant())
                |> Seq.map (fun struct (f, t) -> AstPrinter.synthesizeFlowLink alphabet nextId f.Value t.Value)
                |> Seq.toArray
            topMembers.Add(AstPrinter.synthesizeBlock alphabet nextId (BlockOpener.Anonymous "allow") flows true)

        if allLayerIds.Count > 0 then
            let cycleItems =
                allLayerIds
                |> Seq.map (fun l -> l.Value)
                |> Seq.distinctBy (fun s -> s.ToLowerInvariant())
                |> Seq.toArray
            topMembers.Add(
                AstPrinter.synthesizeBlock
                    alphabet
                    nextId
                    (BlockOpener.Anonymous "invariants")
                    [| AstPrinter.synthesizeIdentProperty nextId "default" "allow"
                       AstPrinter.synthesizeBracketListProperty nextId "no_cycles" cycleItems false |]
                    true)

        topMembers.Add(AstPrinter.synthesizeEndBlock alphabet nextId systemKind None)
        let topMod = AstPrinter.synthesizeModule alphabet nextId systemKind $"{safeProjId}.topology" (topMembers.ToArray())
        files.Add(
            AspecGeneratedFile(
                $"topology{unitExt}",
                printUnit nextId [| AstPrinter.synthesizeDocComment nextId "Топология зависимостей (снята reverse из .slnx)."; topMod |]))

        AspecProjectPlan(safeProjId, rootNamespace, files)

    interface IAspecReversePlanner with
        member this.BuildFromSolution(alphabet, projectName, rootNamespace, projects, edges) =
            this.BuildFromSolution(alphabet, projectName, rootNamespace, projects, edges)
