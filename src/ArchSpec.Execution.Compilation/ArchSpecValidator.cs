using ArchSpec.Execution.Parsing;
using ArchSpec.Execution.Runtime;


using ArchSpec.Compiler.Contract;

namespace ArchSpec.Execution.Compilation;

/// <summary>
/// CLI-friendly validation entry points (ADR-0030). One engine: the per-file diagnostic
/// service over the assembled corpus — there is no standalone-parse second path anymore;
/// legacy flat document formats are retired (ADR-0101 single unit file type).
/// </summary>
public static class ArchSpecValidator
{
    public static void ValidateSpec(
        string path,
        string? specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(parseOptions);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("ArchSpec file not found.", path);
        }

        if (!Path.GetExtension(path).Equals(".ds", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArchSpecParseException(
                $"Not a .ds unit: '{path}'. Single-unit files are the only format (ADR-0101); legacy document formats are retired.");
        }

        var directory = specDirectory ?? Path.GetDirectoryName(path)!;
        ThrowOnDiagnostics(ArchSpecDiagnosticService.ValidateFile(path, directory, parseOptions));
    }

    /// <summary>
    /// Catalog validation rides the per-file diagnostic service: dashboard entries validate
    /// the way the runtime assembles them (imports merged, root filters visible to section
    /// cards); sections route by their own unit kind.
    /// </summary>
    public static void ValidateCatalog(string path, ArchSpecParseOptions? parseOptions = null) =>
        ThrowOnDiagnostics(ArchSpecDiagnosticService.ValidateFile(path, parseOptions: parseOptions));

    private static void ThrowOnDiagnostics(IReadOnlyList<ArchSpecDiagnostic> diagnostics)
    {
        var error = diagnostics.FirstOrDefault(d => d.Severity == ArchSpecDiagnosticSeverity.Error);
        if (error is not null)
        {
            throw new ArchSpecParseException(error.Message);
        }

        foreach (var warning in diagnostics.Where(d => d.Severity == ArchSpecDiagnosticSeverity.Warning))
        {
            Console.Error.WriteLine($"warning: {warning.Message}");
        }
    }
}
