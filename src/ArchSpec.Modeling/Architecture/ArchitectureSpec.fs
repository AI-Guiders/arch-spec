namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.Globalization
open System.IO
open System.Linq
open System.Runtime.InteropServices
open AIGuiders.Platform.Modeling.Core.Identity
open AIGuiders.Platform.Modeling.Language.Parse
open AIGuiders.Platform.Modeling.Language.Parse.Core
open AIGuiders.Platform.Modeling.Language.Parse.Document
open AIGuiders.Platform.Modeling.Language.Parse.Lexing
open AIGuiders.Platform.Modeling.Language.Parse.Project
open AIGuiders.Platform.Modeling.Language.Parse.Syntax

type IArchitectureSpecCompiler =
    abstract LoadLanguage: [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null -> LanguageAlphabet
    abstract Compile: targetPath: string * [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null -> ArchitectureSpec
    abstract CompileProject: projectPath: string * [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null -> ArchitectureSpec
    abstract CompileText: logicalPath: string * specText: string * [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null -> ArchitectureSpec
    abstract FromCompilation: result: CompilationResult * [<Optional; DefaultParameterValue("architecture")>] fallbackName: string -> ArchitectureSpec

[<AbstractClass; Sealed>]
type ArchitectureInvariantLaws =
    static member Evaluate(spec: ArchitectureSpec, unitPath: string) : IReadOnlyList<CompiledUnitDiagnostic> =
        let diags = ResizeArray<CompiledUnitDiagnostic>()

        let addError code message =
            let d =
                LanguageDiagnostic.create 0 0 0 0 message LanguageDiagnosticSeverity.Error
                |> LanguageDiagnostic.withCode code
            diags.Add({ Path = unitPath; Diagnostic = d })

        let layerIds = HashSet<LayerId>()
        for layer in spec.Layers do
            if not (layerIds.Add(layer.Id)) then
                addError "ARCH001" $"Duplicate layer id '{layer.Id}'."
            if layer.Patterns.Length = 0 || layer.Patterns |> Array.forall String.IsNullOrWhiteSpace then
                addError "ARCH002" $"Layer '{layer.Id}' must declare at least one pattern."

        if spec.Layers.Count = 0 then
            diags
        else
            let allowSet = HashSet<struct (LayerId * LayerId)>()
            for allow in spec.AllowRules do
                if not (layerIds.Contains(allow.From)) then
                    addError "ARCH003" $"Unknown source layer '{allow.From}' in allow rule '{allow.From} -> {allow.To}'."
                if not (layerIds.Contains(allow.To)) then
                    addError "ARCH003" $"Unknown target layer '{allow.To}' in allow rule '{allow.From} -> {allow.To}'."
                allowSet.Add(struct (allow.From, allow.To)) |> ignore

            for deny in spec.DenyRules do
                if not (layerIds.Contains(deny.From)) then
                    addError "ARCH003" $"Unknown source layer '{deny.From}' in deny rule '{deny.From} -> {deny.To}'."
                if not (layerIds.Contains(deny.To)) then
                    addError "ARCH003" $"Unknown target layer '{deny.To}' in deny rule '{deny.From} -> {deny.To}'."
                if allowSet.Contains(struct (deny.From, deny.To)) then
                    addError "ARCH004" $"Contradictory rule: '{deny.From} -> {deny.To}' is declared in both allow and deny."

            match spec.CycleScope with
            | CycleScope.Layers cycleLayers ->
                for cycleLayer in cycleLayers do
                    if not (layerIds.Contains(cycleLayer)) then
                        addError "ARCH005" $"Unknown layer '{cycleLayer}' in invariants.no_cycles."
            | CycleScope.AllInternal | CycleScope.Disabled -> ()

            diags

[<Sealed>]
type ArchitectureSpecCompiler
    (
        workspaceSource: ILanguageWorkspaceSource,
        [<Optional; DefaultParameterValue(null: string)>] defaultLanguagePath: string | null
    ) =
    do
        if isNull (box workspaceSource) then
            nullArg (nameof workspaceSource)

    let defaultLangPath =
        if String.IsNullOrWhiteSpace(defaultLanguagePath) then
            Path.Combine(AppContext.BaseDirectory, "specs", "architecture.lang")
        else
            defaultLanguagePath

    static let deriveUnitGroup (unitId: string) : string | null =
        if String.IsNullOrWhiteSpace(unitId) then
            null
        else
            let last = unitId.Split('.', StringSplitOptions.RemoveEmptyEntries) |> Array.tryLast
            match last with
            | Some s when not (String.IsNullOrWhiteSpace(s)) ->
                string (Char.ToUpperInvariant(s[0])) + (if s.Length > 1 then s[1..] else "")
            | _ -> null

    static let parseLayerLanguage (raw: string | null) : string | null =
        if String.IsNullOrWhiteSpace(raw) then
            null
        else
            let norm = PipeTable.unquote(raw).Trim().ToLowerInvariant()
            if String.IsNullOrWhiteSpace(norm) || norm = "any" || norm = "*" then
                null
            else
                norm

    static let createLayersDeclaration
        (alphabet: LanguageAlphabet)
        (sink: ResizeArray<LayerDef>)
        (descriptions: Dictionary<LayerId, string>)
        (getUnitGroupFallback: unit -> string | null)
        (isExternalBlock: unit -> bool)
        =
        let vocab = [ "id"; "kind"; "pattern"; "group"; "role"; "language"; "lang"; "display"; "check"; "description"; "summary"; "label" ]
        ({ Name = "layers"
           Vocabulary = vocab
           CellsToRow =
            fun map ->
                let ext = isExternalBlock ()
                let idRaw = Construct.requireCell map "layers" "<layer>" "id"
                let kindRaw = defaultArg (Construct.tryCell map "kind") (if ext then "external" else "assembly")
                let patternRaw = Construct.requireCell map "layers" idRaw "pattern"
                let patterns = PipeTable.splitCsv patternRaw

                let layerId = LayerId(idRaw)
                let desc =
                    Construct.tryCell map "description"
                    |> Option.orElseWith (fun () -> Construct.tryCell map "summary")
                    |> Option.orElseWith (fun () -> Construct.tryCell map "label")
                match desc with
                | Some d when not (String.IsNullOrWhiteSpace(d)) ->
                    descriptions[layerId] <- PipeTable.unquote(d).Trim()
                | _ -> ()

                let group =
                    match Construct.tryCell map "group" with
                    | Some g when not (String.IsNullOrWhiteSpace(g)) -> PipeTable.unquote(g).Trim()
                    | _ -> if ext then "External" else getUnitGroupFallback ()

                let role =
                    match Construct.tryCell map "role" with
                    | Some r when not (String.IsNullOrWhiteSpace(r)) -> PipeTable.unquote(r).Trim()
                    | _ -> if ext then "external" else null

                let langRaw =
                    Construct.tryCell map "language"
                    |> Option.orElseWith (fun () -> Construct.tryCell map "lang")
                    |> Option.toObj
                let language = parseLayerLanguage langRaw

                let kind =
                    match kindRaw.Trim().ToLowerInvariant() with
                    | "namespace" -> LayerKind.Namespace
                    | "external" -> LayerKind.External
                    | "api" -> LayerKind.Api
                    | _ -> LayerKind.Assembly

                let display = Construct.tryCell map "display" |> Construct.tryParseBoolWith alphabet |> Option.defaultValue true
                let check = Construct.tryCell map "check" |> Construct.tryParseBoolWith alphabet |> Option.defaultValue true

                LayerDef(layerId, kind, patterns, group, role, language, display, check)
           ConstructRow = sink.Add } : Construct.Declaration<LayerDef>)

    static let collectEdgeDocs
        (members: SurfaceAstNode[])
        (blockDoc: string | null)
        (docsByNodeId: IReadOnlyDictionary<Identity<SyntaxNode, NumericId>, string>)
        (target: Dictionary<struct (LayerId * LayerId), string>)
        =
        for m in members do
            match m with
            | SurfaceAstNode.FlowLinkDeclaration link ->
                let doc =
                    match docsByNodeId.TryGetValue(link.Id) with
                    | true, lineDoc -> lineDoc
                    | false, _ -> blockDoc
                if not (String.IsNullOrWhiteSpace(doc)) then
                    target[struct (LayerId(link.FromNode), LayerId(link.ToNode))] <- doc
            | _ -> ()

    static let createGuardsDeclaration (sink: ResizeArray<GuardRule>) =
        let vocab = [ "id"; "scope"; "kind"; "target" ]
        ({ Name = "guards"
           Vocabulary = vocab
           CellsToRow =
            fun map ->
                let idRaw = Construct.requireCell map "guards" "<guard>" "id"
                let scopeRaw = Construct.requireCell map "guards" idRaw "scope"
                let kindRaw = defaultArg (Construct.tryCell map "kind") "syntax"
                let targetRaw = Construct.requireCell map "guards" idRaw "target"
                let patterns = PipeTable.splitCsv targetRaw
                let target =
                    match PipeTable.unquote(kindRaw).Trim().ToLowerInvariant() with
                    | "syntax" -> GuardTarget.SyntaxKinds patterns
                    | "api" -> GuardTarget.ApiSymbols patterns
                    | customKind -> GuardTarget.Custom(customKind, PipeTable.unquote(targetRaw).Trim())
                GuardRule(PipeTable.unquote(idRaw).Trim(), LayerId(PipeTable.unquote(scopeRaw).Trim()), target)
           ConstructRow = sink.Add } : Construct.Declaration<GuardRule>)

    static let projectPrimitives (members: SurfaceAstNode[]) : IReadOnlyList<PrimitiveDef> =
        let list = ResizeArray<PrimitiveDef>()
        let decl: Construct.Declaration<PrimitiveDef> =
            { Name = "primitives"
              Vocabulary = [ "primitive"; "child"; "topology"; "type"; "recursive" ]
              CellsToRow =
                fun m ->
                    let prim = PipeTable.unquote(Construct.requireCell m "primitives" "<primitive>" "primitive").Trim().ToLowerInvariant()
                    let child =
                        Construct.tryCell m "child"
                        |> Option.map (fun s -> PipeTable.unquote(s).Trim().ToLowerInvariant())
                        |> Option.filter (not << String.IsNullOrWhiteSpace)
                        |> Option.toObj
                    let topoRaw =
                        Construct.tryCell m "topology"
                        |> Option.orElseWith (fun () -> Construct.tryCell m "type")
                        |> Option.map (fun s -> PipeTable.unquote(s).Trim().ToLowerInvariant())
                        |> Option.defaultValue "scope"
                    let topology =
                        match topoRaw with
                        | "dag" -> PrimitiveTopology.Dag
                        | "graph" -> PrimitiveTopology.Graph
                        | "set" -> PrimitiveTopology.Set
                        | _ -> PrimitiveTopology.Scope
                    let recursive =
                        Construct.tryCell m "recursive"
                        |> Option.map (fun s -> String.Equals(PipeTable.unquote(s).Trim(), "true", StringComparison.OrdinalIgnoreCase))
                        |> Option.defaultValue true
                    PrimitiveDef(prim, child, topology, recursive)
              ConstructRow = list.Add }
        Construct.projectAst decl None "primitive" members
        list

    static let tryLayerProp (view: UnitGrammar.ContainerView) =
        view.Properties
        |> Seq.tryPick (fun p ->
            if String.Equals(p.Key.Trim(), "layer", StringComparison.OrdinalIgnoreCase) then
                let v = PipeTable.unquote(p.ValueText).Trim()
                if String.IsNullOrWhiteSpace(v) then None else Some(LayerId(v))
            else
                None)
        |> Option.toNullable

    static let rec projectDag (prim: PrimitiveDef) (blk: BlockDeclarationSyntax) : PipelineDef =
        let id = defaultArg blk.Opener.Identifier prim.Primitive
        let title =
            SurfaceAst.tryTitle (SurfaceAstNode.BlockDeclaration blk)
            |> Option.defaultValue id
        let view = UnitGrammar.view blk.Members
        let layerOpt = tryLayerProp view

        let childKw = if String.IsNullOrWhiteSpace(prim.Child) then "stage" else prim.Child.Trim().ToLowerInvariant()
        let nodes = ResizeArray<PipelineNode>()
        for sub in view.Blocks do
            let skw = sub.Opener.Keyword.Trim().ToLowerInvariant()
            if skw = childKw then
                let sid = defaultArg sub.Opener.Identifier childKw
                let stitle =
                    SurfaceAst.tryTitle (SurfaceAstNode.BlockDeclaration sub)
                    |> Option.defaultValue sid
                let slayer = tryLayerProp (UnitGrammar.view sub.Members)
                nodes.Add(PipelineNode.Stage(PipelineStage(sid, stitle, slayer)))
            elif prim.Recursive && skw = prim.Primitive then
                nodes.Add(PipelineNode.SubPipeline(projectDag prim sub))

        let edges =
            blk.Members
            |> Seq.choose (function
                | SurfaceAstNode.FlowLinkDeclaration link -> Some(PipelineEdge(link.FromNode, link.ToNode))
                | _ -> None)
            |> Seq.toArray

        PipelineDef(id, title, nodes, edges, layerOpt)

    static let extractValueItems (prop: PropertySyntax) : seq<string> =
        match prop.Value with
        | PropertyValueSyntax.BracketList items ->
            items |> Seq.map (fun i -> PipeTable.unquote i.Text) |> Seq.filter (not << String.IsNullOrWhiteSpace)
        | PropertyValueSyntax.CommaList items ->
            items |> Seq.map (fun i -> PipeTable.unquote i.Text) |> Seq.filter (not << String.IsNullOrWhiteSpace)
        | PropertyValueSyntax.StringLiteral text ->
            let s = PipeTable.unquote text
            if String.IsNullOrWhiteSpace(s) then Seq.empty else seq { s }
        | _ -> PipeTable.splitBracketOrCommaItems prop.ValueText

    let loadEmbeddedStdlib (compiler: IArchitectureSpecCompiler) =
        let asm = typeof<ArchitectureSpecCompiler>.Assembly
        let resourceFiles =
            asm.GetManifestResourceNames()
            |> Array.filter (fun name ->
                name.StartsWith("stdlib/palettes/", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("stdlib/texts/", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("stdlib/primitives/", StringComparison.OrdinalIgnoreCase))
            |> Array.map (fun name ->
                use stream = asm.GetManifestResourceStream(name)
                use reader = new StreamReader(stream)
                name, reader.ReadToEnd())

        let palettes = Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        let texts = ResizeArray<string option * IReadOnlyDictionary<string, string>>()
        let primitives = ResizeArray<PrimitiveDef>()

        if resourceFiles.Length = 0 then
            palettes, texts :> IReadOnlyList<_>, primitives :> IReadOnlyList<_>
        else
            let alphabet = compiler.LoadLanguage()
            let opts = { LanguageCompileOptions.defaultFor alphabet with IncludeStdlib = false }
            let compiled = LanguageCompiler.compileInMemory alphabet UnitProjectorRegistry.core opts resourceFiles

            for unit in compiled.Units do
                match unit.Kind, unit.Envelope, unit.Payload with
                | _, _, Some(:? PaletteDocument as pd) ->
                    palettes[pd.Id] <- Dictionary<string, string>(pd.Properties, StringComparer.OrdinalIgnoreCase)
                | _, _, Some(:? TextsDocument as td) ->
                    let dict = Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    for b in td.Bindings do
                        if not (String.IsNullOrWhiteSpace(b.Label)) then
                            dict[b.Target.ToString()] <- b.Label.Trim()
                    texts.Add(td.Language, dict)
                | Some kind, Some env, _ when String.Equals(kind, "primitives", StringComparison.OrdinalIgnoreCase) ->
                    primitives.AddRange(projectPrimitives env.Body)
                | _ -> ()

            palettes, texts :> IReadOnlyList<_>, primitives :> IReadOnlyList<_>

    static let loadPaletteColors
        (result: CompilationResult)
        (requestedPaletteId: string | null)
        (diagnostics: ResizeArray<CompiledUnitDiagnostic>)
        (primaryPath: string)
        (embeddedPalettes: IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>)
        : IReadOnlyDictionary<string, string>
        =
        let loaded = Dictionary<string, IReadOnlyDictionary<string, string>>(embeddedPalettes, StringComparer.OrdinalIgnoreCase)
        for unit in result.Units do
            match unit.Payload with
            | Some(:? PaletteDocument as pd) ->
                loaded[pd.Id] <- Dictionary<string, string>(pd.Properties, StringComparer.OrdinalIgnoreCase)
            | _ -> ()

        if not (String.IsNullOrWhiteSpace(requestedPaletteId)) then
            match loaded.TryGetValue(requestedPaletteId) with
            | true, found -> found
            | false, _ ->
                let d =
                    LanguageDiagnostic.create 0 0 0 0 $"Palette '{requestedPaletteId}' is not found." LanguageDiagnosticSeverity.Error
                    |> LanguageDiagnostic.withCode "ARCH008"
                diagnostics.Add({ Path = primaryPath; Diagnostic = d })
                match loaded.TryGetValue("arch_default") with
                | true, std -> std
                | false, _ -> Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        else
            match loaded.TryGetValue("arch_default") with
            | true, std -> std
            | false, _ -> Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)

    static let loadLegendTexts
        (result: CompilationResult)
        (embeddedTexts: IReadOnlyList<string option * IReadOnlyDictionary<string, string>>)
        : IReadOnlyDictionary<string, string>
        =
        let map = Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        let culture = CultureInfo.CurrentUICulture.Name

        let sorted =
            embeddedTexts
            |> Seq.sortBy (fun (langOpt, _) ->
                match langOpt with
                | Some lang when not (String.IsNullOrWhiteSpace(lang)) ->
                    let prefix = lang.Split([| '-'; '_' |])[0]
                    if culture.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) then 1 else 0
                | _ -> 0)

        for _, entries in sorted do
            for kv in entries do
                map[kv.Key] <- kv.Value

        for unit in result.Units do
            match unit.Payload with
            | Some(:? TextsDocument as td) ->
                for b in td.Bindings do
                    if not (String.IsNullOrWhiteSpace(b.Label)) then
                        map[b.Target.ToString()] <- b.Label.Trim()
            | _ -> ()

        map

    member _.DefaultLanguagePath = defaultLangPath

    member this.LoadLanguage([<Optional; DefaultParameterValue(null: string)>] languagePath: string | null) =
        (this :> IArchitectureSpecCompiler).LoadLanguage(languagePath)

    member this.Compile(targetPath: string, [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null) =
        (this :> IArchitectureSpecCompiler).Compile(targetPath, languagePath)

    member this.CompileProject(projectPath: string, [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null) =
        (this :> IArchitectureSpecCompiler).CompileProject(projectPath, languagePath)

    member this.CompileText(logicalPath: string, specText: string, [<Optional; DefaultParameterValue(null: string)>] languagePath: string | null) =
        (this :> IArchitectureSpecCompiler).CompileText(logicalPath, specText, languagePath)

    member this.FromCompilation(result: CompilationResult, [<Optional; DefaultParameterValue("architecture")>] fallbackName: string) =
        (this :> IArchitectureSpecCompiler).FromCompilation(result, fallbackName)

    interface IArchitectureSpecCompiler with
        member _.LoadLanguage(languagePath: string | null) =
            let path = if String.IsNullOrWhiteSpace(languagePath) then defaultLangPath else languagePath
            match workspaceSource.TryReadText(path) with
            | Some text -> LanguageDefinition.parse text
            | None -> raise (FileNotFoundException($"Architecture language definition not found: '{path}'.", path))

        member this.Compile(targetPath: string, languagePath: string | null) =
            if workspaceSource.DirectoryExists(targetPath)
               || targetPath.EndsWith(".asproj", StringComparison.OrdinalIgnoreCase) then
                (this :> IArchitectureSpecCompiler).CompileProject(targetPath, languagePath)
            else
                let alphabet = (this :> IArchitectureSpecCompiler).LoadLanguage(languagePath)
                let opts = { LanguageCompileOptions.defaultFor alphabet with IncludeStdlib = false }

                let lookupPath =
                    if workspaceSource.FileExists(targetPath) then targetPath else Path.GetFullPath(targetPath)

                match workspaceSource.TryReadText(lookupPath) with
                | Some text ->
                    let result = LanguageCompiler.compileInMemory alphabet UnitProjectorRegistry.core opts [| lookupPath, text |]
                    (this :> IArchitectureSpecCompiler).FromCompilation(result, Path.GetFileNameWithoutExtension(lookupPath))
                | None ->
                    raise (FileNotFoundException($"Architecture spec not found: '{lookupPath}'.", lookupPath))

        member this.CompileProject(projectPath: string, languagePath: string | null) =
            let alphabet = (this :> IArchitectureSpecCompiler).LoadLanguage(languagePath)
            let opts = { LanguageCompileOptions.defaultFor alphabet with IncludeStdlib = false }

            let projectTarget =
                if workspaceSource.FileExists(projectPath) || workspaceSource.DirectoryExists(projectPath) then
                    projectPath
                else
                    Path.GetFullPath(projectPath)

            let projectDir =
                if workspaceSource.DirectoryExists(projectTarget) then
                    projectTarget
                else
                    Path.GetDirectoryName(projectTarget)

            if not (workspaceSource.DirectoryExists(projectDir)) then
                raise (DirectoryNotFoundException($"ASpec project directory not found: '{projectDir}'."))

            let projResult = LanguageCompiler.compileProjectWithSource workspaceSource alphabet UnitProjectorRegistry.core opts projectDir
            (this :> IArchitectureSpecCompiler).FromCompilation(projResult, Path.GetFileNameWithoutExtension(projectTarget))

        member this.CompileText(logicalPath: string, specText: string, languagePath: string | null) =
            let alphabet = (this :> IArchitectureSpecCompiler).LoadLanguage(languagePath)
            let opts = { LanguageCompileOptions.defaultFor alphabet with IncludeStdlib = false }
            let result = LanguageCompiler.compileInMemory alphabet UnitProjectorRegistry.core opts [| logicalPath, specText |]
            (this :> IArchitectureSpecCompiler).FromCompilation(result, Path.GetFileNameWithoutExtension(logicalPath))

        member this.FromCompilation(result: CompilationResult, fallbackName: string) =
            let alphabet = (this :> IArchitectureSpecCompiler).LoadLanguage()
            let embeddedPalettes, embeddedTexts, embeddedPrimitives = loadEmbeddedStdlib (this :> IArchitectureSpecCompiler)
            let primitivesByName = Dictionary<string, PrimitiveDef>(StringComparer.OrdinalIgnoreCase)
            for p in embeddedPrimitives do
                primitivesByName[p.Primitive] <- p
            for unit in result.Units do
                match unit.Kind, unit.Envelope with
                | Some kind, Some env when String.Equals(kind, "primitives", StringComparison.OrdinalIgnoreCase) ->
                    for p in projectPrimitives env.Body do
                        primitivesByName[p.Primitive] <- p
                | _ -> ()

            let archUnits =
                result.Units
                |> Seq.filter (fun u ->
                    match u.Kind with
                    | Some kind ->
                        not (String.Equals(kind, "project", StringComparison.OrdinalIgnoreCase))
                        && not (String.Equals(kind, "texts", StringComparison.OrdinalIgnoreCase))
                        && not (String.Equals(kind, "primitives", StringComparison.OrdinalIgnoreCase))
                    | None -> true)
                |> Seq.toArray

            let primaryUnit =
                archUnits
                |> Array.tryFind (fun u ->
                    match u.Kind with
                    | Some kind -> String.Equals(kind, "system", StringComparison.OrdinalIgnoreCase)
                    | None -> false)
                |> Option.orElseWith (fun () -> Array.tryLast archUnits)

            let layers = ResizeArray<LayerDef>()
            let groupPolicies = Dictionary<string, struct (bool * bool)>(StringComparer.OrdinalIgnoreCase)
            let pipelines = ResizeArray<PipelineDef>()
            let guards = ResizeArray<GuardRule>()
            let descriptions = Dictionary<LayerId, string>()
            let allowDocs = Dictionary<struct (LayerId * LayerId), string>()
            let denyDocs = Dictionary<struct (LayerId * LayerId), string>()
            let mutable defaultPolicy = Allowance.Allow
            let mutable modeOverride: VerificationMode option = None
            let noCycles = ResizeArray<LayerId>()
            let mutable cycleScope = CycleScope.Disabled
            let mutable colorBy = ColorByAxis.Role
            let mutable paletteId: string | null = null
            let mutable ns: string | null = null
            let mutable name = if String.IsNullOrWhiteSpace(fallbackName) then "architecture" else fallbackName
            let diagnostics = ResizeArray<CompiledUnitDiagnostic>(result.Diagnostics)

            let mutable currentUnitGroup: string | null = null
            let mutable currentBoundaryGroup: string | null = null
            let mutable isExternalBlock = false

            let layersDecl =
                createLayersDeclaration
                    alphabet
                    layers
                    descriptions
                    (fun () -> if not (isNull currentBoundaryGroup) then currentBoundaryGroup else currentUnitGroup)
                    (fun () -> isExternalBlock)

            let guardsDecl = createGuardsDeclaration guards

            let groupsDecl: Construct.Declaration<struct (string * bool * bool)> =
                { Name = "groups"
                  Vocabulary = [ "group"; "display"; "check" ]
                  CellsToRow =
                    fun map ->
                        let grp = PipeTable.unquote(Construct.requireCell map "groups" "<group>" "group").Trim()
                        let disp = Construct.tryCell map "display" |> Construct.tryParseBoolWith alphabet |> Option.defaultValue true
                        let chk = Construct.tryCell map "check" |> Construct.tryParseBoolWith alphabet |> Option.defaultValue true
                        struct (grp, disp, chk)
                  ConstructRow = fun (struct (g, d, c)) -> groupPolicies[g] <- struct (d, c) }

            let rec processBlock (unitPath: string) (docsByNodeId: IReadOnlyDictionary<Identity<SyntaxNode, NumericId>, string>) (blk: BlockDeclarationSyntax) =
                let kw = blk.Opener.Keyword.Trim().ToLowerInvariant()
                match primitivesByName.TryGetValue(kw) with
                | true, prim ->
                    match prim.Topology with
                    | PrimitiveTopology.Dag ->
                        pipelines.Add(projectDag prim blk)
                    | PrimitiveTopology.Set ->
                        let prevExt = isExternalBlock
                        isExternalBlock <- true
                        try
                            Construct.projectAst layersDecl (Some "layer") "id" blk.Members
                        finally
                            isExternalBlock <- prevExt
                    | PrimitiveTopology.Scope | _ ->
                        let prevBoundary = currentBoundaryGroup
                        currentBoundaryGroup <-
                            SurfaceAst.tryTitle (SurfaceAstNode.BlockDeclaration blk)
                            |> Option.orElse blk.Opener.Identifier
                            |> Option.toObj
                        try
                            let bView = UnitGrammar.view blk.Members
                            for sub in bView.Blocks do
                                processBlock unitPath docsByNodeId sub
                        finally
                            currentBoundaryGroup <- prevBoundary
                | false, _ ->
                    match kw with
                    | "layers" | "layer" ->
                        let nodes =
                            if kw = "layer" then
                                [| SurfaceAstNode.BlockDeclaration blk |]
                            else
                                blk.Members
                        Construct.projectAst layersDecl (Some "layer") "id" nodes
                    | "allow" | "deny" ->
                        let targetDocs = if kw = "allow" then allowDocs else denyDocs
                        let blockDoc =
                            match docsByNodeId.TryGetValue(blk.Id) with
                            | true, d -> d
                            | false, _ -> null
                        collectEdgeDocs blk.Members blockDoc docsByNodeId targetDocs
                    | "invariants" ->
                        let invView = UnitGrammar.view blk.Members
                        for prop in invView.Properties do
                            let key = prop.Key.Trim().ToLowerInvariant()
                            if key = "default" then
                                match PipeTable.unquote(prop.ValueText).Trim().ToLowerInvariant() with
                                | "deny" -> defaultPolicy <- Allowance.Deny
                                | "allow" -> defaultPolicy <- Allowance.Allow
                                | _ ->
                                    let d =
                                        LanguageDiagnostic.create 0 0 0 0 $"Invalid invariants.default '{prop.ValueText}'. Expected 'allow' or 'deny'." LanguageDiagnosticSeverity.Error
                                        |> LanguageDiagnostic.withCode "ARCH006"
                                    diagnostics.Add({ Path = unitPath; Diagnostic = d })
                            elif key = "mode" then
                                match PipeTable.unquote(prop.ValueText).Trim().ToLowerInvariant() with
                                | "strict" -> modeOverride <- Some VerificationMode.Strict
                                | "soft" -> modeOverride <- Some VerificationMode.Soft
                                | _ ->
                                    let d =
                                        LanguageDiagnostic.create 0 0 0 0 $"Invalid invariants.mode '{prop.ValueText}'. Expected 'strict' or 'soft'." LanguageDiagnosticSeverity.Error
                                        |> LanguageDiagnostic.withCode "ARCH009"
                                    diagnostics.Add({ Path = unitPath; Diagnostic = d })
                            elif key = "no_cycles" then
                                let rawCycle = PipeTable.unquote(prop.ValueText).Trim().ToLowerInvariant()
                                if rawCycle = "*" || rawCycle = "all" || rawCycle = "true" then
                                    cycleScope <- CycleScope.AllInternal
                                else
                                    let items = extractValueItems prop |> Seq.map LayerId |> Seq.toArray
                                    noCycles.AddRange(items)
                                    cycleScope <- CycleScope.Layers items
                    | "guards" | "guard" ->
                        let nodes =
                            if kw = "guard" then
                                [| SurfaceAstNode.BlockDeclaration blk |]
                            else
                                blk.Members
                        Construct.projectAst guardsDecl (Some "guard") "id" nodes
                    | "groups" ->
                        Construct.projectAst groupsDecl None "group" blk.Members
                    | "colors" ->
                        let cView = UnitGrammar.view blk.Members
                        for prop in cView.Properties do
                            let k = prop.Key.Trim().ToLowerInvariant()
                            let v = PipeTable.unquote(prop.ValueText).Trim()
                            if k = "by" then
                                match v.ToLowerInvariant() with
                                | "role" -> colorBy <- ColorByAxis.Role
                                | "kind" -> colorBy <- ColorByAxis.Kind
                                | "group" -> colorBy <- ColorByAxis.Group
                                | "layer" -> colorBy <- ColorByAxis.Layer
                                | _ ->
                                    let d =
                                        LanguageDiagnostic.create 0 0 0 0 $"Invalid colors.by '{v}'. Expected: role | kind | group | layer." LanguageDiagnosticSeverity.Error
                                        |> LanguageDiagnostic.withCode "ARCH007"
                                    diagnostics.Add({ Path = unitPath; Diagnostic = d })
                            elif k = "palette" then
                                paletteId <- v
                        for clause in cView.Clauses do
                            match clause.Kind with
                            | ClauseKind.UseClause(kind, target) when String.Equals(kind, "palette", StringComparison.OrdinalIgnoreCase) ->
                                paletteId <- target
                            | _ -> ()
                    | _ -> ()

            for unit in archUnits do
                match unit.Envelope with
                | None -> ()
                | Some env ->
                    currentUnitGroup <- if archUnits.Length > 1 then deriveUnitGroup env.Id else null

                    match primaryUnit with
                    | Some p when obj.ReferenceEquals(unit, p) ->
                        name <- env.Id
                        ns <- Option.toObj env.Namespace
                    | _ -> ()

                    let docsByNodeId: IReadOnlyDictionary<Identity<SyntaxNode, NumericId>, string> =
                        match unit.Tree with
                        | Some tree -> SurfaceAst.collectLeadingDocs tree.Root
                        | None -> Dictionary<Identity<SyntaxNode, NumericId>, string>()

                    for blk in env.View.Blocks do
                        try
                            processBlock unit.Path docsByNodeId blk
                        with :? LanguageParseException as ex ->
                            let d =
                                LanguageDiagnostic.create 0 0 0 0 ex.Message ex.Severity
                                |> LanguageDiagnostic.withCode ex.Code
                            diagnostics.Add({ Path = unit.Path; Diagnostic = d })

            let allowRules = ResizeArray<ArchEdgeRule>()
            let denyRules = ResizeArray<ArchEdgeRule>()

            for edge in result.WiringGraph.Edges do
                if edge.Kind = WiringEdgeKind.Flow then
                    let scopeName =
                        match edge.Scope with
                        | Some s -> s.Path.Text
                        | None -> ""
                    let fromLayer = LayerId(edge.From.Path.Text)
                    let toLayer = LayerId(edge.To.Path.Text)
                    if String.Equals(scopeName, "allow", StringComparison.OrdinalIgnoreCase) then
                        let doc =
                            match allowDocs.TryGetValue(struct (fromLayer, toLayer)) with
                            | true, d -> d
                            | false, _ -> null
                        allowRules.Add(ArchEdgeRule(fromLayer, toLayer, Allowance.Allow, doc))
                    elif String.Equals(scopeName, "deny", StringComparison.OrdinalIgnoreCase) then
                        let doc =
                            match denyDocs.TryGetValue(struct (fromLayer, toLayer)) with
                            | true, d -> d
                            | false, _ -> null
                        denyRules.Add(ArchEdgeRule(fromLayer, toLayer, Allowance.Deny, doc))

            for unit in result.Units do
                match unit.Payload with
                | Some(:? TextsDocument as textsDoc) ->
                    for binding in textsDoc.Bindings do
                        if not (String.IsNullOrWhiteSpace(binding.Label)) then
                            let targetId = binding.Target.LeafName
                            if not (String.IsNullOrWhiteSpace(targetId)) then
                                descriptions[LayerId(targetId)] <- binding.Label.Trim()
                | _ -> ()

            if groupPolicies.Count > 0 then
                for i in 0 .. layers.Count - 1 do
                    let l = layers[i]
                    if not (String.IsNullOrWhiteSpace l.Group) then
                        match groupPolicies.TryGetValue(l.Group) with
                        | true, struct (d, c) ->
                            layers[i] <- LayerDef(l.Id, l.Kind, l.Patterns, l.Group, l.Role, l.Language, l.Display && d, l.Check && c)
                        | false, _ -> ()

            let legendTexts = loadLegendTexts result embeddedTexts
            let unitPath =
                match primaryUnit with
                | Some p -> p.Path
                | None -> name
            let paletteColors = loadPaletteColors result paletteId diagnostics unitPath embeddedPalettes

            let effectiveMode =
                modeOverride
                |> Option.defaultWith (fun () ->
                    if defaultPolicy = Allowance.Deny then VerificationMode.Strict else VerificationMode.Soft)

            let spec =
                ArchitectureSpec(
                    name,
                    ns,
                    layers,
                    allowRules,
                    denyRules,
                    defaultPolicy,
                    noCycles,
                    diagnostics,
                    descriptions,
                    ColorsPolicy(colorBy, paletteId),
                    paletteColors,
                    legendTexts,
                    effectiveMode,
                    pipelines,
                    primitivesByName.Values |> Seq.toArray,
                    guards,
                    cycleScope)

            let lawDiags = ArchitectureInvariantLaws.Evaluate(spec, unitPath)
            if lawDiags.Count = 0 then
                spec
            else
                let allDiags = ResizeArray<CompiledUnitDiagnostic>(diagnostics.Count + lawDiags.Count)
                allDiags.AddRange(diagnostics)
                allDiags.AddRange(lawDiags)
                spec.WithDiagnostics(allDiags)
