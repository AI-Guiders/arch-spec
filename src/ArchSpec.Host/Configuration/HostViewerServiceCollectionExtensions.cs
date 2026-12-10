using System.Globalization;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Host.Services.Abstractions;
using ArchSpec.Host.Services.Connectors;
using ArchSpec.Host.Services.Loading;
using ArchSpec.Host.Services.Platform;
using ArchSpec.Abstractions.Viewer;
using ArchSpec.Surface.Blazor.Configuration;
using ArchSpec.Surface.Blazor.Services.Loading;
using ArchSpec.Surface.Blazor.Services.Presentation;
using ArchSpec.Execution.Runtime.Platform;
using ArchSpec.Execution.Runtime;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Host.Configuration;

/// <summary>Host adapters for platform report bootstrap (ADR-0099 B3 wiring).</summary>
public static class HostViewerServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecHostViewerPlatform(this IServiceCollection services)
    {
        services.AddSingleton<IReportRuntimePaths, HostReportRuntimePaths>();
        services.AddSingleton<IReportConnectorResolver, HostReportConnectorResolver>();
        services.AddSingleton<IReportParseOptionsSource, HostReportParseOptionsSource>();
        services.AddSingleton<IReportBootstrapEnvironment, HostReportBootstrapEnvironment>();
        services.AddSingleton<IReportFieldOptionsCache, HostReportFieldOptionsCache>();
        services.AddSingleton<IFieldOptionsCache, FieldOptionsCache>();
        services.AddSingleton<RuntimeConnectorResolver>();
        services.AddScoped<DashboardSpecLoader>();
        services.AddScoped<IDashboardSpecLoader>(sp => sp.GetRequiredService<DashboardSpecLoader>());
        return services;
    }

    public static IServiceCollection AddArchSpecHostViewerSession(
        this IServiceCollection services,
        CultureInfo uiCulture,
        TimeZoneInfo displayTimeZone) =>
        services.AddArchSpecBlazorViewerSession(uiCulture, displayTimeZone);

    /// <summary>Host → Surface viewer port adapters (ADR-0099 B3).</summary>
    public static IServiceCollection AddArchSpecHostViewerPorts(this IServiceCollection services)
    {
        services.AddSingleton<HostPresentationSignals>();
        services.AddScoped<ICatalogUsageClient, CatalogUsageClientAdapter>();
        services.AddSingleton<IViewerExternalLinksProvider, ViewerExternalLinksProviderAdapter>();
        services.AddSingleton<IViewerShellChrome, ViewerShellChromeAdapter>();
        services.AddSingleton<IViewerPresentationOptions, ViewerPresentationOptionsAdapter>();
        services.AddSingleton<ILayoutSlotRendererRegistry, LayoutSlotRendererRegistry>();
        return services;
    }
}
