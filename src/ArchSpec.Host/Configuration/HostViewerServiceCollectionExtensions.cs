using System.Globalization;
using ArchSpec.Abstractions.Viewer;
using ArchSpec.Surface.Blazor.Configuration;
using ArchSpec.Surface.Blazor.Services.Presentation;

namespace ArchSpec.Host.Configuration;

public static class HostViewerServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecHostViewerSession(
        this IServiceCollection services,
        CultureInfo uiCulture,
        TimeZoneInfo displayTimeZone) =>
        services.AddArchSpecBlazorViewerSession(uiCulture, displayTimeZone);

    public static IServiceCollection AddArchSpecHostViewerPorts(this IServiceCollection services)
    {
        services.AddSingleton<HostPresentationSignals>();
        services.AddSingleton<IViewerExternalLinksProvider, ViewerExternalLinksProviderAdapter>();
        services.AddSingleton<IViewerShellChrome, ViewerShellChromeAdapter>();
        services.AddSingleton<IViewerPresentationOptions, ViewerPresentationOptionsAdapter>();
        return services;
    }
}
