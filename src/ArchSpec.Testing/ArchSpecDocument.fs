namespace ArchSpec.Testing

open System
open System.Collections.Generic
open System.IO
open System.Linq
open System.Runtime.CompilerServices
open ArchSpec.Architecture
open ArchSpec.Architecture.App
open Microsoft.Extensions.DependencyInjection

/// Structured violation produced by verifying an architecture specification.
type ArchSpecViolation =
    { Engine: string
      RuleId: string
      From: LayerId option
      To: LayerId option
      Witness: ViolationWitness }

    override this.ToString() =
        $"[{this.Engine}] {this.RuleId}: {this.Witness.Format()}"

/// Result of verifying an architecture specification against a solution or repository.
type ArchSpecVerificationResult(spec: ArchitectureSpec, reports: IReadOnlyList<EngineReport>) =
    member _.Spec = spec
    member _.Reports = reports

    member _.IsSatisfied =
        not spec.HasErrors
        && reports.Count > 0
        && reports |> Seq.forall (fun r -> r.Passed)

    member _.Violations: IReadOnlyList<ArchSpecViolation> =
        [| for r in reports do
               for c in r.Results do
                   if not c.Passed && not c.Skipped then
                       for v in c.Violations do
                           yield
                               { Engine = r.EngineName
                                 RuleId = c.RuleId
                                 From = Option.ofNullable c.From
                                 To = Option.ofNullable c.To
                                 Witness = v } |]

    member this.EnsureSatisfied() =
        if not this.IsSatisfied then
            invalidOp (this.ToString())

    override this.ToString() =
        if spec.HasErrors then
            spec.Diagnostics
            |> Seq.map (fun d ->
                $"{d.Path}({d.Diagnostic.Span.Line + 1},{d.Diagnostic.Span.Character + 1}): {d.Diagnostic.Severity} {d.Diagnostic.Message}")
            |> String.concat Environment.NewLine
        elif this.IsSatisfied then
            $"OK {spec.Name}"
        else
            this.Violations
            |> Seq.map string
            |> String.concat Environment.NewLine

module internal ArchSpecRuntime =
    let sharedServices =
        lazy
            (let services = ServiceCollection()
             services.AddArchitectureOracle() |> ignore
             services.BuildServiceProvider())

    let resolveExistingPath (path: string) =
        if Path.IsPathRooted(path) then
            Path.GetFullPath(path)
        else
            let fromCwd = Path.GetFullPath(path)
            if File.Exists(fromCwd) || Directory.Exists(fromCwd) then
                fromCwd
            else
                let rec searchUp (dir: DirectoryInfo | null) =
                    match dir with
                    | null -> None
                    | d ->
                        let candidate = Path.GetFullPath(Path.Combine(d.FullName, path))
                        if File.Exists(candidate) || Directory.Exists(candidate) then
                            Some candidate
                        else
                            searchUp d.Parent

                [ Directory.GetCurrentDirectory(); AppContext.BaseDirectory ]
                |> Seq.tryPick (fun start -> searchUp (DirectoryInfo(start)))
                |> Option.defaultValue fromCwd

    let findRepoRoot (startPath: string) =
        let current = if File.Exists(startPath) then Path.GetDirectoryName(startPath) else startPath
        let rec searchUp (dir: DirectoryInfo | null) =
            match dir with
            | null -> None
            | d ->
                let hasGit = Directory.Exists(Path.Combine(d.FullName, ".git"))
                let hasSlnx = Directory.EnumerateFiles(d.FullName, "*.slnx", SearchOption.TopDirectoryOnly).Any()
                if hasGit || hasSlnx then Some d.FullName else searchUp d.Parent

        if isNull current then None else searchUp (DirectoryInfo(current))

    let detectBuildConfiguration () =
        let trimmed = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        let tfmDir = Path.GetDirectoryName(trimmed)
        let cfgDir = if isNull tfmDir then null else Path.GetFileName(Path.GetDirectoryName(tfmDir))
        match cfgDir with
        | "Debug" | "Release" -> cfgDir
        | _ -> null

    let findSolutionIn (dir: string) =
        Directory.EnumerateFiles(dir, "*.slnx", SearchOption.TopDirectoryOnly)
        |> Seq.tryHead
        |> Option.orElseWith (fun () ->
            Directory.EnumerateFiles(dir, "*.sln", SearchOption.TopDirectoryOnly)
            |> Seq.tryHead)
        |> Option.toObj

    let resolveTargetPaths (sourcePath: string option) (solutionOrRootPath: string | null) =
        if String.IsNullOrWhiteSpace(solutionOrRootPath) then
            let anchor = sourcePath |> Option.defaultValue AppContext.BaseDirectory
            let root = findRepoRoot anchor |> Option.defaultWith Directory.GetCurrentDirectory
            root, findSolutionIn root
        else
            let resolved = resolveExistingPath solutionOrRootPath
            if Directory.Exists(resolved) then
                resolved, findSolutionIn resolved
            else
                let dir = Path.GetDirectoryName(resolved) |> Option.ofObj |> Option.defaultWith Directory.GetCurrentDirectory
                let root = findRepoRoot dir |> Option.defaultValue dir
                root, resolved

    let verify (spec: ArchitectureSpec) (sourcePath: string option) (solutionOrRootPath: string | null) (engines: string[]) =
        if spec.HasErrors then
            ArchSpecVerificationResult(spec, Array.empty)
        else
            let repoRoot, solutionPath = resolveTargetPaths sourcePath solutionOrRootPath
            let requestedEngines: IReadOnlyList<string> =
                if isNull engines || engines.Length = 0 then [| "roslyn"; "archunitnet" |] else engines

            let kernel = sharedServices.Value.GetRequiredService<IArchitectureKernel>()
            let discovery = sharedServices.Value.GetRequiredService<IAssemblyDiscovery>()

            let resolvedEngines = kernel.ResolveEngines(requestedEngines)
            let config = detectBuildConfiguration ()
            let assemblyPaths: IReadOnlyList<string> =
                if resolvedEngines |> Seq.exists (fun e -> e.RequiresCompiledAssemblies) then
                    discovery.DiscoverFromRepoRoot(repoRoot, config)
                else
                    Array.empty

            let request =
                ArchitectureKernelRequest(
                    Engines = requestedEngines,
                    AssemblyPaths = assemblyPaths,
                    RepoRoot = repoRoot,
                    SolutionPath = solutionPath,
                    Configuration = config,
                    AllAnchors = true)

            ArchSpecVerificationResult(spec, kernel.Verify(spec, request))

/// Compiled architecture specification ready for programmatic verification.
type ArchSpecDocument private (spec: ArchitectureSpec, sourcePath: string option) =
    member _.Spec = spec
    member _.Name = spec.Name
    member _.HasCompilationErrors = spec.HasErrors

    /// Compiles an .asproj project or directory of .as modules.
    static member FromProject(projectPath: string) =
        ArchSpecDocument.FromProject(projectPath, null)

    /// Compiles an .asproj project or directory of .as modules with an explicit .lang grammar path.
    static member FromProject(projectPath: string, languagePath: string | null) =
        if String.IsNullOrWhiteSpace(projectPath) then
            invalidArg (nameof projectPath) "Project path must not be empty."

        let resolvedProject = ArchSpecRuntime.resolveExistingPath projectPath
        let resolvedLang =
            if String.IsNullOrWhiteSpace(languagePath) then null else ArchSpecRuntime.resolveExistingPath languagePath

        let compiler = ArchSpecRuntime.sharedServices.Value.GetRequiredService<IArchitectureSpecCompiler>()
        let compiled = compiler.CompileProject(resolvedProject, resolvedLang)
        ArchSpecDocument(compiled, Some resolvedProject)

    /// Loads and compiles an .asproj project or a standalone .as module.
    static member Load(targetPath: string) =
        ArchSpecDocument.Load(targetPath, null)

    /// Loads and compiles an .asproj project or a standalone .as module with an explicit .lang grammar path.
    static member Load(targetPath: string, languagePath: string | null) =
        if String.IsNullOrWhiteSpace(targetPath) then
            invalidArg (nameof targetPath) "Target path must not be empty."

        let resolvedTarget = ArchSpecRuntime.resolveExistingPath targetPath
        let resolvedLang =
            if String.IsNullOrWhiteSpace(languagePath) then null else ArchSpecRuntime.resolveExistingPath languagePath

        let compiler = ArchSpecRuntime.sharedServices.Value.GetRequiredService<IArchitectureSpecCompiler>()
        let compiled = compiler.Compile(resolvedTarget, resolvedLang)
        ArchSpecDocument(compiled, Some resolvedTarget)

    /// Compiles an inline architecture specification from text.
    static member FromText(specText: string) =
        ArchSpecDocument.FromText(specText, "inline.as", null)

    /// Compiles an inline architecture specification from text with a logical path.
    static member FromText(specText: string, logicalPath: string) =
        ArchSpecDocument.FromText(specText, logicalPath, null)

    /// Compiles an inline architecture specification from text with a logical path and optional .lang grammar path.
    static member FromText(specText: string, logicalPath: string, languagePath: string | null) =
        if isNull specText then
            nullArg (nameof specText)

        let logical = if String.IsNullOrWhiteSpace(logicalPath) then "inline.as" else logicalPath
        let resolvedLang =
            if String.IsNullOrWhiteSpace(languagePath) then null else ArchSpecRuntime.resolveExistingPath languagePath

        let compiler = ArchSpecRuntime.sharedServices.Value.GetRequiredService<IArchitectureSpecCompiler>()
        let compiled = compiler.CompileText(logical, specText, resolvedLang)
        ArchSpecDocument(compiled, None)

    /// Verifies the specification against the auto-detected solution or repository root.
    member this.Verify() =
        this.Verify(null, Array.empty)

    /// Verifies the specification against a solution or repository root using the specified engines.
    member _.Verify(solutionOrRootPath: string | null, [<ParamArray>] engines: string[]) =
        ArchSpecRuntime.verify spec sourcePath solutionOrRootPath engines

/// Extension methods for verifying an already compiled ArchitectureSpec.
[<Extension>]
type ArchitectureSpecVerifyExtensions =
    [<Extension>]
    static member Verify(spec: ArchitectureSpec) =
        ArchSpecRuntime.verify spec None null Array.empty

    [<Extension>]
    static member Verify(spec: ArchitectureSpec, solutionOrRootPath: string | null, [<ParamArray>] engines: string[]) =
        ArchSpecRuntime.verify spec None solutionOrRootPath engines
