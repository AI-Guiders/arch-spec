using ArchSpec.Architecture;
using ArchSpec.Architecture.Render;

namespace ArchSpec.Architecture.App;

public sealed class ArchitectureOracleApp(
    IArchitectureSpecCompiler compiler,
    IArchitectureKernel kernel,
    IArchitectureRenderPipeline renderPipeline,
    IAssemblyDiscovery assemblyDiscovery,
    IAspecReversePlanner reversePlanner,
    IAspecScaffoldPlanner scaffoldPlanner,
    IScaffoldExecutor scaffoldExecutor,
    ISolutionTopologySource topologySource,
    ArchitectureGraphExportService graphExport)
{
    public int Run(string[] args)
    {
        if (args.Length == 0 || args is ["-h"] or ["--help"])
        {
            PrintHelp();
            return 0;
        }

        try
        {
            var opts = CliOptions.Parse(args);
            return args[0] switch
            {
                "check" => RunCheck(opts),
                "verify" => RunVerify(opts),
                "graph" => RunGraph(opts),
                "watch" => RunWatch(opts),
                "reverse" => RunReverse(opts),
                "scaffold" => RunScaffold(opts),
                var cmd => Unknown(cmd),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private int RunCheck(CliOptions opts)
    {
        var spec = CompileSpecOrFail(opts);
        if (spec is null)
            return 1;

        Console.WriteLine(
            $"OK {spec.Name} ({spec.Layers.Count} layers, {spec.AllowRules.Count} allow, {spec.DenyRules.Count} deny, default={spec.DefaultPolicy.ToString().ToLowerInvariant()})");
        return 0;
    }

    private int RunVerify(CliOptions opts)
    {
        var spec = CompileSpecOrFail(opts);
        if (spec is null)
            return 1;

        var request = opts.ToKernelRequest(kernel, assemblyDiscovery);
        var reports = kernel.Verify(spec, request);

        foreach (var report in reports)
        {
            Console.WriteLine($"Engine={report.EngineName} Assemblies={report.LoadedAssemblyCount} Types={report.LoadedTypeCount}");
            foreach (var res in report.Results)
            {
                Console.WriteLine($"  {res.Summary}");
                if (!res.Passed && !res.Skipped)
                {
                    if (!string.IsNullOrWhiteSpace(res.DocComment))
                        Console.Error.WriteLine($"    note: {res.DocComment}");
                    foreach (var v in res.Violations)
                        Console.Error.WriteLine($"    - {v.Format()}");
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(opts.EmitFormat))
        {
            var scene = kernel.BuildDeclaredScene(spec, reports, opts.ColorByOverride);
            var format = ArchitectureRenderPipeline.ParseFormat(opts.EmitFormat);
            WriteRenderResult(renderPipeline.Render(scene, format), opts.OutPath);
        }

        return reports.All(r => r.Passed) ? 0 : 1;
    }

    private int RunGraph(CliOptions opts)
    {
        var spec = CompileSpecOrFail(opts);
        if (spec is null)
            return 1;

        var scene = opts.Actual
            ? kernel.BuildActualScene(spec, opts.ToKernelRequest(kernel, assemblyDiscovery))
            : kernel.BuildDeclaredScene(spec, colorByOverride: opts.ColorByOverride);

        if (!string.IsNullOrWhiteSpace(opts.LayerFilter))
            scene = kernel.SliceSceneForLayer(scene, new LayerId(opts.LayerFilter));

        if (scene.IsAllClear)
        {
            Console.WriteLine("Dark Cockpit: all clear (0 violations, 0 undeclared edges).");
            return 0;
        }

        var format = ArchitectureRenderPipeline.ParseFormat(opts.Format);
        if (opts.Split)
        {
            var outDir = opts.Require("--out");
            var summary = graphExport.ExportSplit(scene, outDir, format);
            Console.WriteLine($"OK graph split -> {summary.OutputDirectory} (overview + {summary.LayerSlices} layer slices)");
            return 0;
        }

        WriteRenderResult(renderPipeline.Render(scene, format), opts.OutPath);
        return 0;
    }

    private int RunWatch(CliOptions opts)
    {
        var specPath = opts.Require("--spec");
        var outDir = opts.Require("--out");
        var format = ArchitectureRenderPipeline.ParseFormat(opts.Format);
        return graphExport.Watch(specPath, opts.LangPath, outDir, format);
    }

    private int RunReverse(CliOptions opts)
    {
        var slnxPath = Path.GetFullPath(opts.Require("--slnx"));
        var outDir = Path.GetFullPath(opts.Require("--out"));
        var projectName = opts.Get("--name") ?? Path.GetFileNameWithoutExtension(slnxPath);
        var rootNs = opts.Get("--namespace") ?? projectName;

        var alphabet = compiler.LoadLanguage(opts.LangPath);
        var snapshot = topologySource.Load(slnxPath);
        var plan = reversePlanner.BuildFromSolution(alphabet, projectName, rootNs, snapshot.Projects, snapshot.Edges);

        foreach (var file in plan.Files)
        {
            var fullOut = Path.Combine(outDir, file.RelativePath);
            EnsureDir(fullOut);
            File.WriteAllText(fullOut, file.Content);
        }

        Console.WriteLine($"OK reverse {plan.ProjectName} -> {outDir} ({plan.Files.Count} files)");
        return 0;
    }

    private int RunScaffold(CliOptions opts)
    {
        var spec = CompileSpecOrFail(opts);
        if (spec is null)
            return 1;

        var outDir = Path.GetFullPath(opts.Require("--out"));
        var tfm = opts.Get("--tfm") ?? "net11.0";
        var solName = opts.Get("--name");
        var overwrite = opts.HasFlag("--overwrite");

        var plan = scaffoldPlanner.BuildFromSpec(spec, new ScaffoldOptions(solName, tfm));
        var summary = scaffoldExecutor.Execute(plan, outDir, overwrite);

        Console.WriteLine(
            $"OK scaffold {plan.SolutionRelativePath} -> {outDir} (projects={summary.ProjectsCreated}, references={summary.ReferencesAdded})");
        return 0;
    }

    private ArchitectureSpec? CompileSpecOrFail(CliOptions opts)
    {
        var specPath = opts.Require("--spec");
        var spec = compiler.CompileFile(specPath, opts.LangPath);

        foreach (var d in spec.Diagnostics)
        {
            var code = d.Diagnostic.Code?.Value ?? "LP000";
            Console.Error.WriteLine($"{d.Path}({d.Diagnostic.Span.Line + 1},{d.Diagnostic.Span.Character + 1}): {d.Diagnostic.Severity} {code}: {d.Diagnostic.Message}");
        }

        return spec.HasErrors ? null : spec;
    }

    private static void EnsureDir(string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);
    }

    private static void WriteRenderResult(RenderResult result, string? outPath)
    {
        if (string.IsNullOrWhiteSpace(outPath))
        {
            Console.WriteLine(result.Text);
        }
        else
        {
            EnsureDir(outPath);
            File.WriteAllText(outPath, result.Text);
            Console.WriteLine($"Wrote {outPath}");
        }
    }

    private static int Unknown(string cmd)
    {
        Console.Error.WriteLine($"Unknown subcommand: {cmd}");
        PrintHelp();
        return 1;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("architecture-oracle — CompilerPipeline -> Kernel -> RenderPipeline (GUIDERS-ADR-0070 / 0071)");
        Console.WriteLine("  check    --spec <file.as|file.asproj> [--lang <architecture.lang>]");
        Console.WriteLine("  verify   --spec <file.as|file.asproj> (--root <repoRoot> | --solution <slnx|sln> | --assemblies <dir>) [--engine archunitnet|roslyn|all] [--focus <from->to>] [--all-anchors] [--emit elk|abeta] [--out <file>]");
        Console.WriteLine("  graph    --spec <file.as|file.asproj> [--fmt elk|abeta] [--layer <id>] [--split --out <dir>] [--actual --root <repoRoot> [--engine archunitnet|roslyn] [--all]] [--out <file>]");
        Console.WriteLine("  watch    --spec <file.as|file.asproj> --out <dir> [--fmt elk|abeta] [--lang <architecture.lang>]");
        Console.WriteLine("  reverse  --slnx <path.slnx> --out <dir> [--name <projectName>] [--namespace <Ns>]");
        Console.WriteLine("  scaffold --spec <file.as|file.asproj> --out <dir> [--name <Solution>] [--tfm net11.0] [--overwrite]");
    }
}
