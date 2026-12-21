using System.Globalization;
using ArchSpec.Abstractions.Viewer;
using ArchSpec.Abstractions.Visualization;
using ArchSpec.Architecture.App;
using ArchSpec.Host.Plugins;
using ArchSpec.Host.Security;
using ArchSpec.Host.Services.Abstractions;
using ArchSpec.Host.Services.Dev;
using ArchSpec.Stack.Radzen;
using ArchSpec.Surface.Blazor.Configuration;
using ArchSpec.Surface.Blazor.Services.Presentation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;

namespace ArchSpec.Host.Configuration;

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

        var hostBootstrap = bootstrapProvider.GetRequiredService<IHostBootstrap>();
        var tomlLoader = bootstrapProvider.GetRequiredService<IArchSpecTomlLoader>();

        var bootstrap = hostBootstrap.Load(builder.Environment);
        if (OperatingSystem.IsWindows() && !string.IsNullOrWhiteSpace(bootstrap.Host.ServiceName))
        {
            serviceName = bootstrap.Host.ServiceName;
        }

        var accessOptions = new ArchSpecAccessOptions { ApiKey = bootstrap.Access.ApiKey };
        builder.Configuration.AddInMemoryCollection(tomlLoader.Flatten(bootstrap));

        builder.Services.AddArchitectureOracle();
        _ = typeof(ArchSpec.Plugin.Navigation.VsCode.VsCodeNavigationArchSpecPlugin).Assembly;
        _ = typeof(ArchSpec.Plugin.Portal.Architecture.ArchitecturePortalArchSpecPlugin).Assembly;
        builder.Services.AddRadzenRenderStack();

        var hostStackName = string.IsNullOrWhiteSpace(bootstrap.Presentation.RenderStack)
            ? "radzen"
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

        builder.Services.AddSingleton(renderStackSettings);
        builder.Services.AddSingleton<IRenderStackSettings>(renderStackSettings);
        builder.Services.AddSingleton<IRenderStackControlsSpecification>(activeStack.Controls);

        var uiCulture = ResolveUiCulture(bootstrap.Presentation.Language);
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
            options.RequestCultureProviders.Clear();
        });

        var defaultSpecDirectory = string.IsNullOrWhiteSpace(bootstrap.Host.SpecDirectory)
            ? Path.Combine(builder.Environment.ContentRootPath, "specs")
            : Path.GetFullPath(bootstrap.Host.SpecDirectory, builder.Environment.ContentRootPath);

        builder.Services.AddSingleton(bootstrap);
        builder.Services.AddSingleton(accessOptions);
        builder.Services.AddSingleton<ArchSpecAccessValidator>();
        builder.Services.AddSingleton(new ArchSpecHostContext
        {
            DefaultSpecDirectory = defaultSpecDirectory,
            ProductTitle = string.IsNullOrWhiteSpace(bootstrap.Host.ProductTitle) ? "ArchSpec" : bootstrap.Host.ProductTitle,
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

        ArchSpecPluginLoader.RegisterPlugins(
            builder.Services,
            builder.Configuration,
            builder.Environment,
            ArchSpecPluginLoader.LoadManifest(bootstrap),
            pluginLogger);

        builder.Services.AddMemoryCache();
        builder.Services.AddArchSpecHostViewerSession(uiCulture, TimeZoneInfo.Utc);
        builder.Services.AddSingleton<DevSpecReloadNotifier>();
        builder.Services.AddHttpClient();

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddHostedService<DevSpecFileWatcherService>();
        }

        builder.Services.AddSingleton<IDevSpecReloadSignal>(sp =>
            new DevSpecReloadSignalAdapter(sp.GetRequiredService<DevSpecReloadNotifier>()));

        builder.Services.AddSingleton<HostExternalLinksProvider>();
        builder.Services.AddArchSpecHostInfrastructure();
        builder.Services.AddHttpContextAccessor();

        return new ArchSpecHostStartup
        {
            Bootstrap = bootstrap,
            DefaultSpecDirectory = defaultSpecDirectory,
            UiCulture = uiCulture,
            AccessOptions = accessOptions,
        };
    }

    private static CultureInfo ResolveUiCulture(string? configured)
    {
        if (string.IsNullOrWhiteSpace(configured))
        {
            return CultureInfo.GetCultureInfo("ru-RU");
        }

        try
        {
            return CultureInfo.GetCultureInfo(configured.Trim());
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo("ru-RU");
        }
    }
}
