using ArchSpec.Abstractions.Hosting;
using ArchSpec.Compiler.Contract;
using ArchSpec.Composition.Shell;
using ArchSpec.Execution.Compilation;
using ArchSpec.Execution.Parsing;
using ArchSpec.Execution.Runtime;
using ArchSpec.Host.Configuration;
using ArchSpec.Host.Services.Abstractions;

namespace ArchSpec.Host.Services;

/// <summary>Host bootstrap: ops TOML → <c>.dashhost</c> → catalog → default entry @runtime TOML.</summary>
public sealed class HostBootstrapService(
    IReportCompiler reportCompiler,
    IArchSpecTomlLoader tomlLoader,
    IHostPathResolver pathResolver,
    IHostSettingsOverlay settingsOverlay,
    IGitCatalogSynchronizer gitCatalogSynchronizer) : IHostBootstrap
{
    public ArchSpecTomlRoot LoadBootstrap(IHostEnvironment environment) =>
        LoadBootstrapWithHost(environment).Bootstrap;

    public (ArchSpecTomlRoot Bootstrap, HostShellBootstrap HostShell) LoadBootstrapWithHost(
        IHostEnvironment environment)
    {
        var contentRoot = environment.ContentRootPath;
        var skipLocalConfig = ShouldSkipLocalHostOverlay(environment);
        var bootstrapPath = Path.Combine(contentRoot, "dash-spec.toml");

        var bootstrap = File.Exists(bootstrapPath)
            ? tomlLoader.LoadFile(bootstrapPath)
            : new ArchSpecTomlRoot();
        if (File.Exists(bootstrapPath))
        {
            HostBootstrapTomlGuard.RejectLegacyToml(bootstrap, bootstrapPath);
        }

        bootstrap = OverlayOptionalToml(bootstrap, Path.Combine(contentRoot, "dash-spec.dev.toml"));
        if (!skipLocalConfig)
        {
            bootstrap = OverlayOptionalToml(bootstrap, Path.Combine(contentRoot, "dash-spec.local.toml"));
        }

        if (string.IsNullOrWhiteSpace(bootstrap.Host.Dashhost))
        {
            var envHost = Environment.GetEnvironmentVariable("ARCHSPEC_HOST");
            if (!string.IsNullOrWhiteSpace(envHost))
            {
                bootstrap.Host.Dashhost = envHost.Trim();
            }
            else
            {
                bootstrap.Host.Dashhost = TryAutoDiscoverHostSpec(contentRoot, skipLocalConfig) ?? string.Empty;
            }
        }

        if (string.IsNullOrWhiteSpace(bootstrap.Host.Dashhost))
        {
            throw new InvalidOperationException(
                "[host] dashhost is required (declare a 'module host <id>' in the workspace or set ARCHSPEC_HOST).");
        }

        var dashhostPath = pathResolver.ResolveDashhostPath(contentRoot, bootstrap.Host.Dashhost)
            ?? throw new FileNotFoundException(
                $"Host dashhost not found: '{bootstrap.Host.Dashhost}' (content root: {contentRoot}).");

        var document = reportCompiler.ParseHostFile(dashhostPath);
        var hostShell = new HostShellBootstrap { Document = document, FullPath = dashhostPath };
        ApplyHostShell(bootstrap, hostShell);
        ArchSpecDefaultShell.RegisterGridDefault();

        settingsOverlay.Apply(bootstrap);
        gitCatalogSynchronizer.PrepareDeferredSync(bootstrap);

        return (bootstrap, hostShell);
    }

    public CatalogBootstrap LoadCatalog(ArchSpecTomlRoot bootstrap, string contentRoot)
    {
        var catalogPath = pathResolver.ResolveCatalogPath(contentRoot, bootstrap.Dashboard.CatalogPath);
        // ADR-0124: compiled row types ride next to the catalog (dsc build types). Absent
        // assembly = the wire mode; present = the renderer gets honest CLR TItems.
        // ADR-0124: the compiled row types ride next to the catalog — one convention,
        // no upward searching.
        var catalogDir = Path.GetDirectoryName(catalogPath) ?? contentRoot;
        ArchSpec.Execution.Compilation.TypedRowsCompiler.LoadDirectory(catalogDir);
        return new CatalogBootstrap(reportCompiler.ParseCatalogFile(catalogPath), catalogPath);
    }

    public string ResolveActiveSpecFullPath(CatalogBootstrap catalog, string? catalogEntryId = null)
    {
        var entryId = string.IsNullOrWhiteSpace(catalogEntryId)
            ? catalog.Document.DefaultEntryId
            : catalogEntryId;
        return catalog.ResolveEntrySpecFullPath(entryId);
    }

    public ArchSpecAccessOptions LoadAccessOptions(IHostEnvironment environment)
    {
        var bootstrap = LoadBootstrap(environment);
        return new ArchSpecAccessOptions { ApiKey = bootstrap.Access.ApiKey };
    }

    public ArchSpecTomlRoot Load(IHostEnvironment environment)
    {
        var bootstrap = LoadBootstrap(environment);
        var catalog = LoadCatalog(bootstrap, environment.ContentRootPath);
        var specPath = ResolveActiveSpecFullPath(catalog);
        if (!File.Exists(specPath))
        {
            throw new FileNotFoundException("ArchSpec file not found.", specPath);
        }

        var specText = File.ReadAllText(specPath);
        var configPath = pathResolver.ResolveRuntimeConfigPath(specPath, specText);
        var runtime = tomlLoader.LoadFile(configPath);
        runtime.Dashboard.CatalogPath = bootstrap.Dashboard.CatalogPath;
        ValidateRuntimeConfig(runtime, configPath);
        return runtime;
    }

    private void ApplyHostShell(ArchSpecTomlRoot bootstrap, HostShellBootstrap hostShell)
    {
        var host = hostShell.Document;
        var hostDirectory = Path.GetDirectoryName(hostShell.FullPath)!;
        var tomlCatalog = bootstrap.Dashboard.CatalogPath;
        var dashhostCatalog = string.IsNullOrWhiteSpace(host.CatalogPath)
            ? null
            : pathResolver.ResolveCatalogPath(hostDirectory, host.CatalogPath);
        bootstrap.Dashboard.CatalogPath = HostOpsResolution.ResolveCatalogPath(
            tomlCatalog,
            dashhostCatalog,
            tomlCatalog);

        // ADR-0112 §6: the `host` block is the settings home; the legacy configuration/
        // presentation blocks keep serving un-migrated host modules — host block wins per key.
        string? Pick(string key, IReadOnlyDictionary<string, string> legacy)
        {
            if (host.Host.TryGetValue(key, out var fromHost) && !string.IsNullOrWhiteSpace(fromHost))
            {
                return fromHost.Trim();
            }

            return legacy.TryGetValue(key, out var fromLegacy) && !string.IsNullOrWhiteSpace(fromLegacy)
                ? fromLegacy.Trim()
                : null;
        }

        if (Pick("language", host.Configuration) is { } language)
        {
            bootstrap.Presentation.Language = ArchSpecCultures.Parse(language).Name;
        }

        if (Pick("display_timezone", host.Configuration) is { } timeZone)
        {
            bootstrap.Presentation.DisplayTimeZone = timeZone;
        }

        if (Pick("color_scheme", host.Presentation) is { } colorScheme)
        {
            bootstrap.Presentation.ColorScheme = colorScheme;
        }

        if (Pick("large_field_filter_layout", host.Presentation) is { } filterLayout)
        {
            bootstrap.Presentation.LargeFieldFilterLayout = filterLayout;
        }

        if (Pick("render", host.Presentation) is { } renderStack)
        {
            bootstrap.Presentation.RenderStack = renderStack;
        }

        if (Pick("provider_default", host.Presentation) is { } providerDefault)
        {
            bootstrap.Plugins.DefaultProviderId = providerDefault;
        }
    }

    private string? TryAutoDiscoverHostSpec(string contentRoot, bool skipLocalConfig)
    {
        var searchDirs = skipLocalConfig
            ? new[]
            {
                Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "samples", "demo")),
                Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "samples", "ai-landscape")),
                Path.Combine(contentRoot, "archspec"),
                contentRoot,
            }
            : new[]
            {
                Path.Combine(contentRoot, "archspec"),
                contentRoot,
                Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "samples", "ai-landscape")),
                Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "samples", "demo")),
            };

        foreach (var dir in searchDirs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var found = reportCompiler.TryDiscoverHostSpecPath(dir, skipLocalConfig);
            if (!string.IsNullOrWhiteSpace(found))
            {
                return found;
            }
        }

        return null;
    }

    private static bool ShouldSkipLocalHostOverlay(IHostEnvironment environment) =>
        string.Equals(environment.EnvironmentName, "E2E", StringComparison.OrdinalIgnoreCase)
        || string.Equals(
            Environment.GetEnvironmentVariable("ARCHSPEC_SKIP_LOCAL_CONFIG"),
            "1",
            StringComparison.Ordinal);

    private ArchSpecTomlRoot OverlayOptionalToml(ArchSpecTomlRoot root, string path)
    {
        if (!File.Exists(path))
        {
            return root;
        }

        var overlay = tomlLoader.LoadFile(path);
        HostBootstrapTomlGuard.RejectLegacyToml(overlay, path);
        return tomlLoader.Merge(root, overlay);
    }

    private static void ValidateRuntimeConfig(ArchSpecTomlRoot root, string configPath)
    {
        HostBootstrapTomlGuard.RejectLegacyRuntimeLinks(root, configPath);

        if (root.Plugins.Load.Count == 0)
        {
            throw new InvalidOperationException(
                $"Config '{configPath}' must define [[plugins.load]] entries.");
        }

        if (root.Providers.Values.All(section => string.IsNullOrWhiteSpace(section.ConnectionString)))
        {
            throw new InvalidOperationException(
                $"Config '{configPath}' must define at least one [providers.*] connection_string.");
        }
    }
}
