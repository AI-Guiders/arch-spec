namespace ArchSpec.Architecture

open System
open System.Collections.Generic
open System.Linq
open System.Runtime.InteropServices

[<Sealed; AllowNullLiteral>]
type ScaffoldOptions
    (
        [<Optional; DefaultParameterValue(null: string)>] SolutionName: string,
        [<Optional; DefaultParameterValue("net11.0")>] TargetFramework: string,
        [<Optional; DefaultParameterValue("src")>] SourceFolder: string
    ) =
    member _.SolutionName = SolutionName
    member _.TargetFramework = TargetFramework
    member _.SourceFolder = SourceFolder

[<Sealed>]
type ScaffoldProject(LayerId: LayerId, ProjectName: string, RelativeProjectPath: string, TargetFramework: string) =
    member _.LayerId = LayerId
    member _.ProjectName = ProjectName
    member _.RelativeProjectPath = RelativeProjectPath
    member _.TargetFramework = TargetFramework

[<Sealed>]
type ScaffoldReference(FromProject: string, ToProject: string) =
    member _.FromProject = FromProject
    member _.ToProject = ToProject

[<Sealed>]
type ScaffoldPlan
    (
        SolutionName: string,
        SolutionRelativePath: string,
        SourceFolder: string,
        TargetFramework: string,
        Projects: IReadOnlyList<ScaffoldProject>,
        References: IReadOnlyList<ScaffoldReference>
    ) =
    member _.SolutionName = SolutionName
    member _.SolutionRelativePath = SolutionRelativePath
    member _.SourceFolder = SourceFolder
    member _.TargetFramework = TargetFramework
    member _.Projects = Projects
    member _.References = References

type IAspecScaffoldPlanner =
    abstract BuildFromSpec: spec: ArchitectureSpec * [<Optional; DefaultParameterValue(null: ScaffoldOptions)>] options: ScaffoldOptions -> ScaffoldPlan

type IScaffoldExecutor =
    abstract Execute: plan: ScaffoldPlan * outputRoot: string * [<Optional; DefaultParameterValue(false)>] overwrite: bool -> ScaffoldExecutionSummary

[<Sealed>]
type AspecScaffoldPlanner() =
    static let toPascalIdentifier (raw: string) =
        let parts = raw.Split([| '.'; '_'; '-'; ' ' |], StringSplitOptions.RemoveEmptyEntries)
        String.Concat(
            parts
            |> Array.map (fun p ->
                string (Char.ToUpperInvariant(p[0])) + (if p.Length > 1 then p[1..] else "")))

    static let deriveProjectName (layer: LayerDef) (defaultPrefix: string) =
        let exact =
            layer.Patterns
            |> Array.tryFind (fun p -> not (p.Contains('*')) && not (p.Contains('?')))
        match exact with
        | Some e when not (String.IsNullOrWhiteSpace(e)) -> e.Trim()
        | _ ->
            let first = layer.Patterns |> Array.tryHead |> Option.defaultValue "" |> fun s -> s.Trim()
            let stripped =
                first.Replace(".*", "", StringComparison.Ordinal)
                    .Replace("*", "", StringComparison.Ordinal)
                    .Replace("?", "", StringComparison.Ordinal)
                    .Trim('.')
            if not (String.IsNullOrWhiteSpace(stripped)) then
                stripped
            else
                $"{defaultPrefix}.{toPascalIdentifier layer.Id.Value}"

    member _.BuildFromSpec(spec: ArchitectureSpec, [<Optional; DefaultParameterValue(null: ScaffoldOptions)>] options: ScaffoldOptions) =
        (Unchecked.defaultof<IAspecScaffoldPlanner> |> ignore)
        let opts = if isNull (box options) then ScaffoldOptions() else options
        if spec.HasErrors then
            invalidOp "Cannot scaffold from an ASpec with compilation/invariant errors."

        let assemblyLayers =
            spec.Layers
            |> Seq.filter (fun l -> l.Kind = LayerKind.Assembly)
            |> Seq.toArray

        let solBaseName =
            if not (String.IsNullOrWhiteSpace(opts.SolutionName)) then
                opts.SolutionName.Trim()
            else
                toPascalIdentifier (if not (String.IsNullOrWhiteSpace(spec.Namespace)) then spec.Namespace else spec.Name)

        let srcDir =
            if String.IsNullOrWhiteSpace(opts.SourceFolder) then
                "src"
            else
                opts.SourceFolder.Trim().Trim('/', '\\')

        let projectNameByLayer = Dictionary<LayerId, string>()
        let usedNames = HashSet<string>(StringComparer.OrdinalIgnoreCase)
        let projects = ResizeArray<ScaffoldProject>(assemblyLayers.Length)

        for layer in assemblyLayers do
            let rawName = deriveProjectName layer solBaseName
            let mutable uniqueName = rawName
            let mutable suffix = 2
            while not (usedNames.Add(uniqueName)) do
                uniqueName <- $"{rawName}.{suffix}"
                suffix <- suffix + 1

            projectNameByLayer[layer.Id] <- uniqueName
            projects.Add(ScaffoldProject(layer.Id, uniqueName, $"{srcDir}/{uniqueName}/{uniqueName}.csproj", opts.TargetFramework))

        let references = ResizeArray<ScaffoldReference>()
        let seenRefs = HashSet<string * string>()

        for allow in spec.AllowRules do
            if not (allow.From.Equals(allow.To)) then
                match projectNameByLayer.TryGetValue(allow.From), projectNameByLayer.TryGetValue(allow.To) with
                | (true, fromProj), (true, toProj) ->
                    let key = fromProj.ToLowerInvariant(), toProj.ToLowerInvariant()
                    if seenRefs.Add(key) then
                        references.Add(ScaffoldReference(fromProj, toProj))
                | _ -> ()

        ScaffoldPlan(solBaseName, $"{solBaseName}.slnx", srcDir, opts.TargetFramework, projects, references)

    interface IAspecScaffoldPlanner with
        member this.BuildFromSpec(spec, options) = this.BuildFromSpec(spec, options)
