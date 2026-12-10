using ArchSpec.Execution.Runtime;
using ArchSpec.Execution.Parsing;
using ArchSpec.Composition.Plugins;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Host.Services.Health;

public sealed class ArchSpecCatalogHealthService(
    CatalogSourceState catalogState,
    ArchSpecParseOptionsProvider parseOptionsProvider,
    IReportCompiler reportCompiler)
{
    public ArchSpecHealthReport Evaluate()
    {
        var errors = new List<string>();
        var catalog = catalogState.Current;

        foreach (var entry in catalog.Document.Entries)
        {
            try
            {
                var specPath = catalog.ResolveEntrySpecFullPath(entry.Id);
                if (!File.Exists(specPath))
                {
                    errors.Add($"[{entry.Id}] ArchSpec file not found: {specPath}");
                    continue;
                }

                var text = File.ReadAllText(specPath);
                var document = reportCompiler.Compile(
                    text,
                    Path.GetDirectoryName(specPath),
                    parseOptionsProvider.CreateOptions()).Document;
                foreach (var message in DashboardValidationCollector.Collect(document))
                {
                    errors.Add($"[{entry.Id}] {message}");
                }
            }
            catch (Exception ex)
            {
                AppendEntryErrors(errors, entry.Id, ex.Message);
            }
        }

        return new ArchSpecHealthReport(errors.Count == 0, errors);
    }

    private static void AppendEntryErrors(List<string> errors, string entryId, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            errors.Add($"[{entryId}] Unknown error.");
            return;
        }

        foreach (var line in message.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            errors.Add($"[{entryId}] {line}");
        }
    }
}

public sealed record ArchSpecHealthReport(bool DashboardLoadable, IReadOnlyList<string> DashboardErrors);
