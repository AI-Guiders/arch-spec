using ArchSpec.Architecture;
using ArchSpec.Architecture.Render;

namespace ArchSpec.Architecture.App;

public sealed record GraphExportSummary(
    string OutputDirectory,
    int FilesWritten,
    int LayerSlices);

public sealed class ArchitectureGraphExportService(
    IArchitectureSpecCompiler compiler,
    IArchitectureKernel kernel,
    IArchitectureRenderPipeline renderPipeline)
{
    public GraphExportSummary ExportSplit(ArchitectureScene scene, string outDir, RenderFormat format)
    {
        var fullOut = Path.GetFullPath(outDir);
        Directory.CreateDirectory(fullOut);

        var written = 0;
        var overviewResult = renderPipeline.Render(scene, format);
        var overviewPath = Path.Combine(fullOut, "overview.mmd");
        WriteIfChanged(overviewPath, overviewResult.Text);
        written++;

        var layersDir = Path.Combine(fullOut, "layers");
        Directory.CreateDirectory(layersDir);

        var slices = kernel.BuildLayerSlices(scene);
        var expectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var slice in slices)
        {
            var fileName = SanitizeFileName(slice.LayerId.Value) + ".mmd";
            expectedNames.Add(fileName);
            var sliceResult = renderPipeline.Render(slice.Scene, format);
            WriteIfChanged(Path.Combine(layersDir, fileName), sliceResult.Text);
            written++;
        }

        foreach (var stale in Directory.EnumerateFiles(layersDir, "*.mmd"))
        {
            if (!expectedNames.Contains(Path.GetFileName(stale)))
                File.Delete(stale);
        }

        return new GraphExportSummary(fullOut, written, slices.Count);
    }

    public int Watch(string specPath, string? langPath, string outDir, RenderFormat format)
    {
        var fullSpec = Path.GetFullPath(specPath);
        var watchDir = Directory.Exists(fullSpec) ? fullSpec : Path.GetDirectoryName(fullSpec)!;
        var fullOut = Path.GetFullPath(outDir);

        void RenderOnce()
        {
            var spec = compiler.CompileFile(fullSpec, langPath);
            foreach (var d in spec.Diagnostics)
            {
                var code = d.Diagnostic.Code?.Value ?? "LP000";
                Console.Error.WriteLine($"{d.Path}({d.Diagnostic.Span.Line + 1},{d.Diagnostic.Span.Character + 1}): {d.Diagnostic.Severity} {code}: {d.Diagnostic.Message}");
            }

            if (spec.HasErrors)
                return;

            var scene = kernel.BuildDeclaredScene(spec);
            var summary = ExportSplit(scene, fullOut, format);
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] OK {spec.Name} -> {summary.OutputDirectory} (overview + {summary.LayerSlices} layer slices)");
        }

        RenderOnce();
        Console.WriteLine($"Watching {watchDir} (*.as, *.asproj, *.lang). Press Ctrl+C to stop.");

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        using var dirtySignal = new ManualResetEventSlim(false);
        using var watcher = new FileSystemWatcher(watchDir)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime,
        };

        void OnFsEvent(object _, FileSystemEventArgs e)
        {
            if (e.FullPath.EndsWith(".as", StringComparison.OrdinalIgnoreCase)
                || e.FullPath.EndsWith(".asproj", StringComparison.OrdinalIgnoreCase)
                || e.FullPath.EndsWith(".lang", StringComparison.OrdinalIgnoreCase))
            {
                dirtySignal.Set();
            }
        }

        watcher.Changed += OnFsEvent;
        watcher.Created += OnFsEvent;
        watcher.Renamed += (s, e) => OnFsEvent(s, e);
        watcher.EnableRaisingEvents = true;

        while (!cts.IsCancellationRequested)
        {
            try
            {
                dirtySignal.Wait(cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            Thread.Sleep(250);
            dirtySignal.Reset();
            try
            {
                RenderOnce();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] ERR {ex.Message}");
            }
        }

        return 0;
    }

    private static void WriteIfChanged(string path, string text)
    {
        if (File.Exists(path) && string.Equals(File.ReadAllText(path), text, StringComparison.Ordinal))
            return;
        File.WriteAllText(path, text);
    }

    private static string SanitizeFileName(string raw) =>
        new(raw.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').ToArray());
}
