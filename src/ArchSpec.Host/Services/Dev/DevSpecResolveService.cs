using ArchSpec.Execution.Parsing;
using ArchSpec.Execution.Runtime;
using ArchSpec.Execution.Resolution;
using ArchSpec.Composition.Plugins;
using ArchSpec.Host.Configuration;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Host.Services.Abstractions;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Host.Services.Dev;

public sealed class DevSpecResolveService(
    ArchSpecHostContext hostContext,
    IWebHostEnvironment environment,
    IHostPathResolver pathResolver,
    ArchSpecParseOptionsProvider parseOptionsProvider,
    IReportCompiler reportCompiler)
{
    public DevSpecResolveResult ResolveConfiguredSpec()
    {
        var relative = hostContext.DefaultSpecRelativePath;
        if (string.IsNullOrWhiteSpace(relative))
        {
            return DevSpecResolveResult.Fail("Dashboard spec path is not configured.");
        }

        var specPath = pathResolver.ResolveSpecPath(environment.ContentRootPath, relative);
        return ResolveFile(specPath);
    }

    public DevSpecResolveResult ResolveFile(string specFullPath)
    {
        try
        {
            if (!File.Exists(specFullPath))
            {
                return DevSpecResolveResult.Fail($"ArchSpec file not found: {specFullPath}");
            }

            var text = File.ReadAllText(specFullPath);
            var document = reportCompiler.Compile(
                text,
                Path.GetDirectoryName(specFullPath),
                CreateDevResolveParseOptions()).Document;
            var library = SpecLibraryComposer.Load(
                specFullPath,
                document.DiagramLibraryPath?.Value,
                hostContext.DefaultSpecDirectory,
                document);

            var export = SpecResolveExporter.Export(document, library);
            return DevSpecResolveResult.Ok(export, specFullPath, document.DiagramLibraryPath?.Value);
        }
        catch (Exception ex)
        {
            return DevSpecResolveResult.Fail(ex.Message);
        }
    }

    /// <summary>Dev inspector: validate the configured module file without merging tab archspecs (see <see cref="ArchSpecParseOptions.Editor"/>).</summary>
    private ArchSpecParseOptions CreateDevResolveParseOptions()
    {
        var runtime = parseOptionsProvider.CreateOptions();
        return new ArchSpecParseOptions
        {
            MergeReferencedTabModules = false,
            ExtensionBlockKeywords = runtime.ExtensionBlockKeywords,
            ExtensionBlockPluginIds = runtime.ExtensionBlockPluginIds,
            PhraseTemplates = runtime.PhraseTemplates,
            KnownActionHandlers = runtime.KnownActionHandlers,
            KnownInteractionHandlers = runtime.KnownInteractionHandlers,
            KnownClickSources = runtime.KnownClickSources,
        };
    }
}

public sealed record DevSpecResolveResult(
    bool Success,
    ResolvedSpecExport? Export,
    string? SpecPath,
    string? DiagramLibraryPath,
    string? Error)
{
    public static DevSpecResolveResult Ok(
        ResolvedSpecExport export,
        string specPath,
        string? diagramLibraryPath) =>
        new(true, export, specPath, diagramLibraryPath, null);

    public static DevSpecResolveResult Fail(string error) =>
        new(false, null, null, null, error);
}
