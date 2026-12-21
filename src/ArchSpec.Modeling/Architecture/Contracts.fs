namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.Runtime.InteropServices
open AIGuiders.Platform.Modeling.LanguageIntelligence.Relations
open AIGuiders.Platform.Modeling.Notations.Bracket

type ActualEdgeStatus =
    | Allowed = 0
    | Denied = 1
    | Undeclared = 2

[<Struct; CustomEquality; NoComparison>]
type SceneGroup =
    val private _value: string

    new(value: string) =
        if String.IsNullOrWhiteSpace(value) then
            invalidArg (nameof value) "SceneGroup must not be empty."
        { _value = value.Trim() }

    static member Platform = SceneGroup("Platform")
    static member External = SceneGroup("External")

    member this.Value = if isNull this._value then "" else this._value

    member this.Equals(other: SceneGroup) =
        StringComparer.OrdinalIgnoreCase.Equals(this.Value, other.Value)

    override this.Equals(obj: obj) =
        match obj with
        | :? SceneGroup as other -> this.Equals(other)
        | _ -> false

    override this.GetHashCode() =
        StringComparer.OrdinalIgnoreCase.GetHashCode(this.Value)

    override this.ToString() = this.Value

    interface IEquatable<SceneGroup> with
        member this.Equals(other) = this.Equals(other)

    static member op_Equality(a: SceneGroup, b: SceneGroup) = a.Equals(b)
    static member op_Inequality(a: SceneGroup, b: SceneGroup) = not (a.Equals(b))

[<Sealed>]
type ViolationWitness
    (
        ProjectName: string,
        TargetSymbol: string,
        [<Optional>] CodeEditAnchor: RelationSpec,
        [<Optional; DefaultParameterValue(null: string)>] FallbackLocation: string
    ) =
    member _.ProjectName = ProjectName
    member _.TargetSymbol = TargetSymbol
    member _.CodeEditAnchor = CodeEditAnchor
    member _.FallbackLocation = FallbackLocation

    member _.FormatAnchor() =
        if isNull (box CodeEditAnchor) then
            if not (isNull FallbackLocation) then FallbackLocation else ProjectName
        else
            match CodeEditAnchor with
            | RelationSpec.CodeEdit (CodeTarget.Symbol (DocumentRef.File file, sym)) ->
                let textHint = CodeEditWireEncoding.tryDecodeText sym.Container
                let textVal = Option.toObj textHint
                let memberName = sym.Name
                let hasMember = not (String.IsNullOrWhiteSpace(memberName))
                let hasText = not (String.IsNullOrWhiteSpace(textVal))
                if hasMember && hasText then
                    $"[Kind:CodeEdit; File:{file.Value}; Member:{memberName}; Text:{textVal}]"
                elif hasMember then
                    $"[Kind:CodeEdit; File:{file.Value}; Member:{memberName}]"
                elif hasText then
                    $"[Kind:CodeEdit; File:{file.Value}; Text:{textVal}]"
                else
                    $"[Kind:CodeEdit; File:{file.Value}]"
            | _ ->
                if not (isNull FallbackLocation) then FallbackLocation else ProjectName

    member this.Format() = $"{this.FormatAnchor()} -> {TargetSymbol}"

[<Sealed>]
type ObservedLayerEdge
    (
        fromLayer: LayerId,
        toLayer: LayerId,
        projects: IReadOnlyList<string>,
        witnesses: IReadOnlyList<ViolationWitness>
    ) =
    member _.From = fromLayer
    member _.To = toLayer
    member _.Projects = projects
    member _.Witnesses = witnesses
    member _.ProjectCount = projects.Count

[<Sealed>]
type ObservedGuardFinding(GuardId: string, Scope: LayerId, Witness: ViolationWitness) =
    member _.GuardId = GuardId
    member _.Scope = Scope
    member _.Witness = Witness

[<Sealed>]
type ObservedArchitecture
    (
        EngineName: string,
        LoadedAssemblyCount: int,
        LoadedTypeCount: int,
        LayerStats: IReadOnlyDictionary<LayerId, ObservedLayerStats>,
        Edges: IReadOnlyList<ObservedLayerEdge>,
        ProjectGraph: ObservedDependencyGraph,
        Warnings: IReadOnlyList<ViolationWitness>,
        [<Optional; DefaultParameterValue(null: IReadOnlyDictionary<string, ObservedProjectInfo>)>] Projects: IReadOnlyDictionary<string, ObservedProjectInfo>,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<ObservedGuardFinding>)>] GuardFindings: IReadOnlyList<ObservedGuardFinding>
    ) =
    member _.EngineName = EngineName
    member _.LoadedAssemblyCount = LoadedAssemblyCount
    member _.LoadedTypeCount = LoadedTypeCount
    member _.LayerStats = LayerStats
    member _.Edges = Edges
    member _.ProjectGraph = ProjectGraph
    member _.Warnings = Warnings
    member _.Projects = Projects
    member _.GuardFindings = GuardFindings

[<Sealed>]
type ArchitectureEngineOptions
    (
        AssemblyPaths: IReadOnlyList<string>,
        [<Optional; DefaultParameterValue(null: string)>] Configuration: string,
        [<Optional; DefaultParameterValue(null: string)>] RepoRoot: string,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<string>)>] ProjectPaths: IReadOnlyList<string>,
        [<Optional; DefaultParameterValue(null: string)>] SolutionPath: string,
        [<Optional; DefaultParameterValue(2)>] MaxWitnessesPerProject: int,
        [<Optional; DefaultParameterValue(25)>] MaxWitnessesPerEdge: int,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<GuardRule>)>] Guards: IReadOnlyList<GuardRule>
    ) =
    member _.AssemblyPaths = AssemblyPaths
    member _.Configuration = Configuration
    member _.RepoRoot = RepoRoot
    member _.ProjectPaths = ProjectPaths
    member _.SolutionPath = SolutionPath
    member _.MaxWitnessesPerProject = MaxWitnessesPerProject
    member _.MaxWitnessesPerEdge = MaxWitnessesPerEdge
    member _.Guards = Guards

[<Sealed>]
type ArchCheckResult
    (
        ruleId: string,
        fromLayer: Nullable<LayerId>,
        toLayer: Nullable<LayerId>,
        passed: bool,
        skipped: bool,
        summary: string,
        docComment: string | null,
        violations: IReadOnlyList<ViolationWitness>
    ) =
    member _.RuleId = ruleId
    member _.From = fromLayer
    member _.To = toLayer
    member _.Passed = passed
    member _.Skipped = skipped
    member _.Summary = summary
    member _.DocComment = docComment
    member _.Violations = violations

[<Sealed>]
type EngineReport
    (
        engineName: string,
        loadedAssemblyCount: int,
        loadedTypeCount: int,
        results: IReadOnlyList<ArchCheckResult>
    ) =
    member _.EngineName = engineName
    member _.LoadedAssemblyCount = loadedAssemblyCount
    member _.LoadedTypeCount = loadedTypeCount
    member _.Results = results
    member _.Passed = results |> Seq.forall (fun r -> r.Passed || r.Skipped)
    member _.FailedCount = results |> Seq.filter (fun r -> not r.Passed && not r.Skipped) |> Seq.length

type IArchitectureEngine =
    abstract Name: string
    abstract RequiresCompiledAssemblies: bool
    abstract Observe: layers: IReadOnlyList<LayerDef> * options: ArchitectureEngineOptions -> ObservedArchitecture

type IAssemblyDiscovery =
    abstract DiscoverFromDirectory: dir: string -> IReadOnlyList<string>
    abstract DiscoverFromRepoRoot: repoRoot: string * [<Optional; DefaultParameterValue(null: string)>] preferredConfig: string -> IReadOnlyList<string>
    abstract IndexAssembliesInDirectories: directories: IReadOnlyList<string> -> IReadOnlyDictionary<string, string>

[<Sealed>]
type ScaffoldExecutionSummary(solutionPath: string, projectsCreated: int, referencesAdded: int) =
    member _.SolutionPath = solutionPath
    member _.ProjectsCreated = projectsCreated
    member _.ReferencesAdded = referencesAdded

[<Sealed>]
type SceneNode
    (
        Id: LayerId,
        Kind: LayerKind,
        Group: SceneGroup,
        [<Optional; DefaultParameterValue(null: string)>] Description: string,
        [<Optional; DefaultParameterValue(null: string)>] Role: string,
        [<Optional; DefaultParameterValue(null: NodeStyle)>] Style: NodeStyle
    ) =
    member _.Id = Id
    member _.Kind = Kind
    member _.Group = Group
    member _.Description = Description
    member _.Role = Role
    member _.Style = Style

[<Sealed>]
type SceneEdge(fromLayer: LayerId, toLayer: LayerId, status: ActualEdgeStatus, projects: IReadOnlyList<string>) =
    member _.From = fromLayer
    member _.To = toLayer
    member _.Status = status
    member _.Projects = projects
    member _.ProjectCount = projects.Count

[<Sealed>]
type ArchitectureScene
    (
        Title: string,
        IsActual: bool,
        DarkCockpit: bool,
        Nodes: IReadOnlyList<SceneNode>,
        Edges: IReadOnlyList<SceneEdge>
    ) =
    member _.Title = Title
    member _.IsActual = IsActual
    member _.DarkCockpit = DarkCockpit
    member _.Nodes = Nodes
    member _.Edges = Edges
    member _.IsAllClear = DarkCockpit && IsActual && Edges.Count = 0

    member _.WithEdges(newEdges: IReadOnlyList<SceneEdge>) =
        ArchitectureScene(Title, IsActual, DarkCockpit, Nodes, newEdges)

[<Sealed>]
type ArchitectureKernelRequest
    (
        Engines: IReadOnlyList<string>,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<string>)>] AssemblyPaths: IReadOnlyList<string>,
        [<Optional; DefaultParameterValue(null: string)>] RepoRoot: string,
        [<Optional; DefaultParameterValue(null: string)>] SolutionPath: string,
        [<Optional; DefaultParameterValue(null: string)>] Configuration: string,
        [<Optional>] FocusEdge: Nullable<ValueTuple<LayerId, LayerId>>,
        [<Optional; DefaultParameterValue(false)>] AllAnchors: bool,
        [<Optional; DefaultParameterValue(false)>] IncludeAllowed: bool,
        [<Optional>] ColorByOverride: Nullable<ColorByAxis>
    ) =
    member _.Engines = Engines
    member _.AssemblyPaths = AssemblyPaths
    member _.RepoRoot = RepoRoot
    member _.SolutionPath = SolutionPath
    member _.Configuration = Configuration
    member _.FocusEdge = FocusEdge
    member _.AllAnchors = AllAnchors
    member _.IncludeAllowed = IncludeAllowed
    member _.ColorByOverride = ColorByOverride

[<Sealed>]
type LayerSceneSlice(layerId: LayerId, scene: ArchitectureScene) =
    member _.LayerId = layerId
    member _.Scene = scene

type IArchitectureKernel =
    abstract ResolveEngines: names: IReadOnlyList<string> -> IReadOnlyList<IArchitectureEngine>
    abstract Verify: spec: ArchitectureSpec * request: ArchitectureKernelRequest -> IReadOnlyList<EngineReport>
    abstract BuildDeclaredScene: spec: ArchitectureSpec * [<Optional; DefaultParameterValue(null: IReadOnlyList<EngineReport>)>] reports: IReadOnlyList<EngineReport> * [<Optional>] colorByOverride: Nullable<ColorByAxis> -> ArchitectureScene
    abstract BuildActualScene: spec: ArchitectureSpec * request: ArchitectureKernelRequest -> ArchitectureScene
    abstract SliceSceneForLayer: scene: ArchitectureScene * focusLayer: LayerId -> ArchitectureScene
    abstract BuildLayerSlices: scene: ArchitectureScene -> IReadOnlyList<LayerSceneSlice>
