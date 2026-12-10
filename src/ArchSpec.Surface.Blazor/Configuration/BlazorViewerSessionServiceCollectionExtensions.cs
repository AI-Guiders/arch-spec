using System.Globalization;
using ArchSpec.Abstractions.Viz;
using ArchSpec.Surface.Blazor.Commands;
using ArchSpec.Surface.Blazor.Services;
using ArchSpec.Surface.Blazor.Services.Localization;
using ArchSpec.Surface.Blazor.Services.Presentation;
using ArchSpec.Surface.Blazor.Services.Diagnostics;
using ArchSpec.Surface.Blazor.Services.Rendering;
using ArchSpec.Viz.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchSpec.Surface.Blazor.Configuration;

/// <summary>Viewer session + UI services (ADR-0099 B3.3). Host registers platform adapters separately.</summary>
public static class BlazorViewerSessionServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecBlazorViewerSession(
        this IServiceCollection services,
        CultureInfo uiCulture,
        TimeZoneInfo displayTimeZone)
    {
        services.AddSingleton<LoadTrace>();
        services.AddScoped<ICardCellDrillState, CardCellDrillState>();
        services.AddScoped<ICardFoldState, CardFoldState>();
        services.AddSingleton<ReportFormatDefaultsAmbient>();
        services.AddScoped<ICardRenderer, CardRenderService>();
        services.AddScoped<IDashboardSession, DashboardSessionService>();
        services.AddScoped<DashboardFilterUiState>();
        services.AddScoped<CardLocalFilterUiStore>();
        services.AddScoped<IDashboardCultureAmbient>(_ =>
            new DashboardCultureAmbient(uiCulture, displayTimeZone));
        services.AddScoped<DashboardLocalizer>();
        services.TryAddScoped<ICommandTargetHighlighter, NullCommandTargetHighlighter>();
        services.AddScoped<DashboardRefreshCoordinator>();
        services.AddScoped<DashboardHostCommandCoordinator>();
        services.AddScoped<DashboardPageController>();
        return services;
    }
}
