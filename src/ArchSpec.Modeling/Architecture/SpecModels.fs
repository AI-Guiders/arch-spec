namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.Linq
open System.Runtime.InteropServices
open AIGuiders.Platform.Modeling.Language.Parse.Core
open AIGuiders.Platform.Modeling.Language.Parse.Document

[<Struct; CustomEquality; NoComparison>]
type LayerId =
    val private _value: string

    new(value: string) =
        if String.IsNullOrWhiteSpace(value) then
            invalidArg (nameof value) "LayerId must not be empty."
        { _value = value.Trim() }

    member this.Value = if isNull this._value then "" else this._value

    member this.Equals(other: LayerId) =
        StringComparer.OrdinalIgnoreCase.Equals(this.Value, other.Value)

    override this.Equals(obj: obj) =
        match obj with
        | :? LayerId as other -> this.Equals(other)
        | _ -> false

    override this.GetHashCode() =
        StringComparer.OrdinalIgnoreCase.GetHashCode(this.Value)

    override this.ToString() = this.Value

    interface IEquatable<LayerId> with
        member this.Equals(other) = this.Equals(other)

    static member op_Equality(a: LayerId, b: LayerId) = a.Equals(b)
    static member op_Inequality(a: LayerId, b: LayerId) = not (a.Equals(b))

type LayerKind =
    | Assembly = 0
    | Namespace = 1
    | External = 2
    | Api = 3

type Allowance =
    | Allow = 0
    | Deny = 1

type ColorByAxis =
    | Role = 0
    | Kind = 1
    | Group = 2
    | Layer = 3

type VerificationMode =
    | Soft = 0
    | Strict = 1

[<RequireQualifiedAccess>]
type CycleScope =
    | Disabled
    | AllInternal
    | Layers of layers: IReadOnlyList<LayerId>

type PrimitiveTopology =
    | Scope = 0
    | Dag = 1
    | Graph = 2
    | Set = 3

[<Sealed>]
type PrimitiveDef(Primitive: string, Child: string | null, Topology: PrimitiveTopology, Recursive: bool) =
    member _.Primitive = Primitive
    member _.Child = Child
    member _.Topology = Topology
    member _.Recursive = Recursive

[<Sealed; AllowNullLiteral>]
type ColorsPolicy
    (
        [<Optional; DefaultParameterValue(ColorByAxis.Role)>] By: ColorByAxis,
        [<Optional; DefaultParameterValue(null: string)>] PaletteId: string
    ) =
    member _.By = By
    member _.PaletteId = PaletteId

[<Sealed; AllowNullLiteral>]
type NodeStyle(classId: string, fill: string, stroke: string, color: string, legendLabel: string) =
    member _.ClassId = classId
    member _.Fill = fill
    member _.Stroke = stroke
    member _.Color = color
    member _.LegendLabel = legendLabel

[<Sealed>]
type LayerDef
    (
        Id: LayerId,
        Kind: LayerKind,
        Patterns: string[],
        [<Optional; DefaultParameterValue(null: string)>] Group: string,
        [<Optional; DefaultParameterValue(null: string)>] Role: string,
        [<Optional; DefaultParameterValue(null: string)>] Language: string,
        [<Optional; DefaultParameterValue(true)>] Display: bool,
        [<Optional; DefaultParameterValue(true)>] Check: bool
    ) =
    member _.Id = Id
    member _.Kind = Kind
    member _.Patterns = Patterns
    member _.Group = Group
    member _.Role = Role
    member _.Language = Language
    member _.Display = Display
    member _.Check = Check

[<Sealed>]
type ArchEdgeRule(fromLayer: LayerId, toLayer: LayerId, kind: Allowance, docComment: string | null) =
    member _.From = fromLayer
    member _.To = toLayer
    member _.Kind = kind
    member _.DocComment = docComment

[<Sealed>]
type PipelineStage(Id: string, Title: string, Layer: Nullable<LayerId>) =
    member _.Id = Id
    member _.Title = Title
    member _.Layer = Layer

[<Sealed>]
type PipelineEdge(From: string, To: string) =
    member _.From = From
    member _.To = To

[<Sealed>]
type PipelineDef
    (
        Id: string,
        Title: string,
        Nodes: IReadOnlyList<PipelineNode>,
        Edges: IReadOnlyList<PipelineEdge>,
        Layer: Nullable<LayerId>
    ) =
    member _.Id = Id
    member _.Title = Title
    member _.Nodes = Nodes
    member _.Edges = Edges
    member _.Layer = Layer

and PipelineNode =
    | Stage of PipelineStage
    | SubPipeline of PipelineDef

[<RequireQualifiedAccess>]
type GuardTarget =
    | SyntaxKinds of kinds: string[]
    | ApiSymbols of patterns: string[]
    | Custom of kind: string * target: string

[<Sealed>]
type GuardRule(Id: string, Scope: LayerId, Target: GuardTarget) =
    member _.Id = Id
    member _.Scope = Scope
    member _.Target = Target

[<Sealed>]
type ArchitectureSpec
    (
        Name: string,
        Namespace: string | null,
        Layers: IReadOnlyList<LayerDef>,
        AllowRules: IReadOnlyList<ArchEdgeRule>,
        DenyRules: IReadOnlyList<ArchEdgeRule>,
        DefaultPolicy: Allowance,
        NoCycles: IReadOnlyList<LayerId>,
        Diagnostics: IReadOnlyList<CompiledUnitDiagnostic>,
        [<Optional; DefaultParameterValue(null: IReadOnlyDictionary<LayerId, string>)>] LayerDescriptions: IReadOnlyDictionary<LayerId, string>,
        [<Optional; DefaultParameterValue(null: ColorsPolicy)>] Colors: ColorsPolicy,
        [<Optional; DefaultParameterValue(null: IReadOnlyDictionary<string, string>)>] PaletteColors: IReadOnlyDictionary<string, string>,
        [<Optional; DefaultParameterValue(null: IReadOnlyDictionary<string, string>)>] LegendTexts: IReadOnlyDictionary<string, string>,
        [<Optional; DefaultParameterValue(VerificationMode.Soft)>] Mode: VerificationMode,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<PipelineDef>)>] Pipelines: IReadOnlyList<PipelineDef>,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<PrimitiveDef>)>] Primitives: IReadOnlyList<PrimitiveDef>,
        [<Optional; DefaultParameterValue(null: IReadOnlyList<GuardRule>)>] Guards: IReadOnlyList<GuardRule>,
        [<Optional>] cycleScope: CycleScope
    ) =
    let effectiveCycleScope =
        match box cycleScope with
        | null ->
            if isNull NoCycles || NoCycles.Count = 0 then CycleScope.Disabled else CycleScope.Layers NoCycles
        | _ -> cycleScope

    member _.Name = Name
    member _.Namespace = Namespace
    member _.Layers = Layers
    member _.AllowRules = AllowRules
    member _.DenyRules = DenyRules
    member _.DefaultPolicy = DefaultPolicy
    member _.NoCycles = NoCycles
    member _.CycleScope = effectiveCycleScope
    member _.Diagnostics = Diagnostics
    member _.LayerDescriptions = LayerDescriptions
    member _.Colors = Colors
    member _.PaletteColors = PaletteColors
    member _.LegendTexts = LegendTexts
    member _.Mode = Mode
    member _.Pipelines = if isNull Pipelines then Array.empty :> IReadOnlyList<PipelineDef> else Pipelines
    member _.Primitives = if isNull Primitives then Array.empty :> IReadOnlyList<PrimitiveDef> else Primitives
    member _.Guards = if isNull Guards then Array.empty :> IReadOnlyList<GuardRule> else Guards

    member _.HasErrors =
        Diagnostics
        |> Seq.exists (fun d -> d.Diagnostic.Severity = LanguageDiagnosticSeverity.Error)

    member _.ErrorMessages: IReadOnlyList<string> =
        Diagnostics
        |> Seq.filter (fun d -> d.Diagnostic.Severity = LanguageDiagnosticSeverity.Error)
        |> Seq.map (fun d -> $"{d.Path}: {d.Diagnostic.Message}")
        |> Seq.toArray
        :> IReadOnlyList<string>

    member _.WithDiagnostics(newDiagnostics: IReadOnlyList<CompiledUnitDiagnostic>) =
        ArchitectureSpec(
            Name,
            Namespace,
            Layers,
            AllowRules,
            DenyRules,
            DefaultPolicy,
            NoCycles,
            newDiagnostics,
            LayerDescriptions,
            Colors,
            PaletteColors,
            LegendTexts,
            Mode,
            Pipelines,
            Primitives,
            Guards,
            effectiveCycleScope)

[<Sealed>]
type ObservedLayerStats(projectCount: int, typeCount: int) =
    member _.ProjectCount = projectCount
    member _.TypeCount = typeCount

[<Sealed>]
type ObservedDependencyGraph
    (
        edgesByProject: IReadOnlyDictionary<string, HashSet<string>>,
        layersByProject: IReadOnlyDictionary<string, IReadOnlySet<LayerId>>
    ) =
    member _.EdgesByProject = edgesByProject
    member _.LayersByProject = layersByProject

[<Sealed>]
type ObservedProjectInfo
    (
        projectName: string,
        language: string | null,
        [<Optional; DefaultParameterValue(null: string)>] projectPath: string
    ) =
    member _.ProjectName = projectName
    member _.Language = language
    member _.ProjectPath = projectPath
