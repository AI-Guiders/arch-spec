using System.Globalization;
using ArchSpec.Surface.Blazor.Services.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Surface.Blazor.Configuration;

/// <summary>Viewer session + UI services.</summary>
public static class BlazorViewerSessionServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecBlazorViewerSession(
        this IServiceCollection services,
        CultureInfo uiCulture,
        TimeZoneInfo displayTimeZone)
    {
        _ = uiCulture;
        _ = displayTimeZone;
        services.AddScoped<DashboardLocalizer>();
        return services;
    }
}
