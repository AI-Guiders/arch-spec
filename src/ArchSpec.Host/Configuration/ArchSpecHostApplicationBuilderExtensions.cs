using System.Globalization;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Abstractions.Viewer;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Compiler.Contract;
using ArchSpec.Execution.Parsing;
using ArchSpec.Execution.Runtime;
using ArchSpec.Stack.SelfMade;
using ArchSpec.Host.Data;
using ArchSpec.Host.Plugins;
using ArchSpec.Host.Security;
using ArchSpec.Host.Services.Abstractions;
using ArchSpec.Host.Services.Connectors;
using ArchSpec.Host.Services.Dev;
using ArchSpec.Host.Services.Diagnostics;
using ArchSpec.Host.Services.Git;
using ArchSpec.Host.Services.Health;
using ArchSpec.Host.Services.Loading;
using ArchSpec.Composition.Plugins;
using ArchSpec.Host.Services.Settings;
using ArchSpec.Surface.Blazor;
using ArchSpec.Surface.Blazor.Commands;
using ArchSpec.Surface.Blazor.Configuration;
using ArchSpec.Surface.Blazor.Services.Presentation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OutWit.Database.EntityFramework.Extensions;

namespace ArchSpec.Host.Configuration;

/// <summary>ArchSpec host deploy entry: bootstrap, DB, git, connectors, viewer wiring (ADR-0099 B3.4).</summary>
public static class ArchSpecHostApplicationBuilderExtensions
{
    public static async Task<ArchSpecHostStartup> AddArchSpecHostAsync(
        this WebApplicationBuilder builder)
    {
        var serviceName = "ArchSpecHost";
        if (OperatingSystem.IsWindows())
        {
            builder.Host.UseWindowsService(options => options.ServiceName = serviceName);
        }

        var bootstrapServices = new ServiceCollection();
        bootstrapServices.AddLogging();
        bootstrapServices.AddArchSpecHostInfrastructure();
#pragma warning disable ASP0000
        await using var bootstrapProvider = bootstrapServices.BuildServiceProvider();
#pragma warning restore ASP0000

        var reportCompiler = bootstrapProvider.GetRequiredService<IReportCompiler>();
        var hostBootstrap = bootstrapProvider.GetRequiredService<IHostBootstrap>();
        var hostDatabase = bootstrapProvider.GetRequiredService<IHostDatabaseInitializer>();
        var tomlLoader = bootstrapProvider.GetRequiredService<IArchSpecTomlLoader>();
        var pathResolver = bootstrapProvider.GetRequiredService<IHostPathResolver>();

        var (bootstrap, hostShell) = hostBootstrap.LoadBootstrapWithHost(builder.Environment);
        if (OperatingSystem.IsWindows() && !string.IsNullOrWhiteSpace(bootstrap.Host.ServiceName))
        {
            serviceName = bootstrap.Host.ServiceName;
        }

        var catalog = hostBootstrap.LoadCatalog(bootstrap, builder.Environment.ContentRootPath);
        var catalogState = new CatalogSourceState(catalog);
        var defaultSpecPath = hostBootstrap.ResolveActiveSpecFullPath(catalog);
        var dashSpecToml = hostBootstrap.Load(builder.Environment);
        var defaultSpecText = await File.ReadAllTextAsync(defaultSpecPath);
        var startupConfigPath = pathResolver.ResolveRuntimeConfigPath(defaultSpecPath, defaultSpecText);
        var startupRuntimeReference = reportCompiler.ReadRuntimePath(defaultSpecText)
            ?? throw new InvalidOperationException("Default catalog entry .archspec must declare @runtime.");

        var accessOptions = new ArchSpecAccessOptions { ApiKey = bootstrap.Access.ApiKey };
        builder.Configuration.AddInMemoryCollection(tomlLoader.Flatten(dashSpecToml));

        // Render stacks (ADR-0112): the chosen stack routes families; the color_scheme
        // token flows to the stacks as-is — each stack reads it its own way.
        builder.Services.AddSelfMadeRenderStack();

        var hostStackName = string.IsNullOrWhiteSpace(bootstrap.Presentation.RenderStack)
            ? "selfmade"
            : bootstrap.Presentation.RenderStack.Trim();
        var registeredStacks = builder.Services
            .Where(d => d.ServiceType == typeof(IRenderStack))
            .Select(d => d.ImplementationInstance as IRenderStack
                ?? (d.ImplementationType is { } t ? (IRenderStack)Activator.CreateInstance(t)! : null))
            .Where(s => s is not null)
            .Cast<IRenderStack>()
            .ToArray();
        var activeStack = registeredStacks.FirstOrDefault(s =>
            string.Equals(s.Name, hostStackName, StringComparison.OrdinalIgnoreCase))
            ?? registeredStacks[0];

        var renderStackSettings = new RenderStackSettings
        {
            HostStack = hostStackName,
            ColorScheme = string.IsNullOrWhiteSpace(bootstrap.Presentation.ColorScheme)
                ? activeStack.DefaultThemeToken
                : bootstrap.Presentation.ColorScheme.Trim(),
            DefaultThemeToken = activeStack.DefaultThemeToken,
            Themes = activeStack.Themes,
            HeadComponent = activeStack.HeadComponent,
            ScriptsComponent = activeStack.ScriptsComponent,
        };

        if (activeStack.Themes.Count > 0 &&
            !string.IsNullOrWhiteSpace(bootstrap.Presentation.ColorScheme) &&
            !activeStack.Themes.Any(t => string.Equals(t.Token, bootstrap.Presentation.ColorScheme.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            using var bootstrapLogFactory = LoggerFactory.Create(logging => logging.AddConsole());
            bootstrapLogFactory.CreateLogger("ArchSpec.HostBootstrap").LogWarning(
                "color_scheme '{Scheme}' is not in the '{Stack}' stack theme dictionary ({Words}) — rendering '{Default}' instead (ADR-0112 §2).",
                bootstrap.Presentation.ColorScheme.Trim(),
                activeStack.Name,
                string.Join(", ", activeStack.Themes.Select(t => t.Token)),
                activeStack.DefaultThemeToken);
        }

        builder.Services.AddSingleton(renderStackSettings);
        builder.Services.AddSingleton<IRenderStackSettings>(renderStackSettings);
        builder.Services.AddSingleton<IRenderStackControlsSpecification>(activeStack.Controls);

        var uiCulture = ResolveUiCulture(bootstrap.Presentation.Language);
        var displayTimeZone = DashboardCultureAmbient.ResolveTimeZone(bootstrap.Presentation.DisplayTimeZone);
        LabelFormat.DisplayTimeZone = displayTimeZone;
        LabelFormat.UiCulture = uiCulture;
        TooltipTemplate.CellValueFormatter = static value => LabelFormat.FormatObject(value);

        // SQL dialects register lazily inside Execution.Compilation — but row-source plugins
        // may resolve a dialect before anything compiled a query (fresh process, file-watcher
        // reparse). Register the built-ins eagerly so the registry is never observed empty.
        ArchSpec.Execution.Compilation.SqlDialectResolver.Resolve(
            ArchSpec.Modeling.Parse.Document.SqlDialect.TSql);

        // UI copy SSOT is resx (ADR-0077): IStringLocalizer reads CurrentUICulture.
        // RequestLocalization middleware covers HTTP; Blazor Server circuits render on pool threads,
        // so the process-wide default UI culture must match the host language too.
        CultureInfo.DefaultThreadCurrentUICulture = uiCulture;

        builder.Services.AddLocalization();
        builder.Services.Configure<RequestLocalizationOptions>(options =>
        {
            var supported = new[]
            {
                CultureInfo.GetCultureInfo("ru-RU"),
                CultureInfo.GetCultureInfo("en-US"),
                CultureInfo.GetCultureInfo("en-GB"),
            };
            options.SupportedCultures = supported;
            options.SupportedUICultures = supported;
            options.DefaultRequestCulture = new RequestCulture(uiCulture);

            // Host language is the SSOT (ADR-0090: applied on host restart).
            // Default providers would let the browser's Accept-Language override it.
            options.RequestCultureProviders.Clear();
        });

        var defaultSpecRelativePath = pathResolver.ToHostSpecReference(
            builder.Environment.ContentRootPath,
            defaultSpecPath);
        var defaultSpecDirectory = Path.GetDirectoryName(defaultSpecPath)!;

        builder.Services.AddSingleton(bootstrap);
        builder.Services.AddSingleton(hostShell);
        builder.Services.AddSingleton(catalogState);
        builder.Services.AddSingleton(accessOptions);
        builder.Services.AddSingleton<ArchSpecAccessValidator>();
        builder.Services.AddSingleton(new ArchSpecHostContext
        {
            StartupRuntimeConfigPath = startupConfigPath,
            StartupRuntimeReference = startupRuntimeReference,
            DefaultSpecRelativePath = defaultSpecRelativePath,
            DefaultSpecDirectory = defaultSpecDirectory,
            Catalog = catalog,
            HostShell = hostShell,
        });

        builder.Services.AddArchSpecBlazorViewerShell();
        builder.Services.AddArchSpecHostViewerPorts();

        var dataProtectionKeys = Path.Combine(builder.Environment.ContentRootPath, "data-protection-keys");
        Directory.CreateDirectory(dataProtectionKeys);
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeys))
            .SetApplicationName("ArchSpec.Host");

        using var pluginLoggerFactory = LoggerFactory.Create(logging => logging.AddConsole());
        var pluginLogger = pluginLoggerFactory.CreateLogger("ArchSpec.Plugins");

        var contributorRegistry = ArchSpecPluginLoader.RegisterPlugins(
            builder.Services,
            builder.Configuration,
            builder.Environment,
            ArchSpecPluginLoader.LoadManifest(dashSpecToml),
            pluginLogger);

        builder.Services.AddSingleton(new ArchSpecParseOptionsProvider(contributorRegistry));

        var connectorManifest = ConnectorPluginLoader.LoadManifest(dashSpecToml);
        ConnectorPluginLoader.RegisterPlugins(
            builder.Services,
            builder.Configuration,
            builder.Environment,
            connectorManifest,
            NullLogger.Instance);

        builder.Services.AddMemoryCache();
        builder.Services.AddArchSpecHostViewerPlatform();
        builder.Services.AddArchSpecHostViewerSession(uiCulture, displayTimeZone);
        builder.Services.AddSingleton<ArchSpecCatalogHealthService>();
        builder.Services.AddSingleton<DevSpecReloadNotifier>();
        builder.Services.AddHttpClient();

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddSingleton<DevSpecResolveService>();
            builder.Services.AddHostedService<DevSpecFileWatcherService>();
        }

        builder.Services.AddSingleton<IDevSpecReloadSignal>(sp =>
            new DevSpecReloadSignalAdapter(sp.GetRequiredService<DevSpecReloadNotifier>()));

        builder.Services.AddSingleton<GitCatalogSyncService>();
        builder.Services.AddHostedService<GitCatalogSyncBackgroundService>();
        builder.Services.AddSingleton<HostExternalLinksProvider>();

        builder.Services.AddSingleton(hostDatabase);
        builder.Services.AddArchSpecHostInfrastructure();
        var hostDbPath = hostDatabase.ResolveDatabasePath(bootstrap);
        hostDatabase.EnsureDatabase(hostDbPath);

        var telemetryStore = new ArchSpec.Host.Services.Telemetry.HostTelemetryStore();
        telemetryStore.InitializeDatabase(hostDbPath, reportCompiler);
        builder.Services.AddSingleton(telemetryStore);
        builder.Services.AddHostedService(sp => sp.GetRequiredService<ArchSpec.Host.Services.Telemetry.HostTelemetryStore>());
        builder.Logging.AddProvider(new ArchSpec.Host.Services.Telemetry.HostTelemetryLoggerProvider(telemetryStore));

        builder.Services.AddDbContext<ArchSpecHostDbContext>(options =>
            options.UseWitDb($"Data Source={hostDbPath}"));
        builder.Services.AddScoped<HostSettingsService>();
        builder.Services.AddScoped<CatalogUsageService>();
        builder.Services.AddHttpContextAccessor();

        return new ArchSpecHostStartup
        {
            Bootstrap = bootstrap,
            HostShell = hostShell,
            Catalog = catalog,
            CatalogState = catalogState,
            DefaultSpecPath = defaultSpecPath,
            StartupConfigPath = startupConfigPath,
            StartupRuntimeReference = startupRuntimeReference,
            DefaultSpecRelativePath = defaultSpecRelativePath,
            DefaultSpecDirectory = defaultSpecDirectory,
            UiCulture = uiCulture,
            DisplayTimeZone = displayTimeZone,
            AccessOptions = accessOptions,
            HostDatabasePath = hostDbPath,
            HostDatabase = hostDatabase,
        };
    }

    private static CultureInfo ResolveUiCulture(string? language) =>
        ArchSpecCultures.Parse(
            string.IsNullOrWhiteSpace(language) ? ArchSpecCultures.BootstrapDefaultName : language);
}
