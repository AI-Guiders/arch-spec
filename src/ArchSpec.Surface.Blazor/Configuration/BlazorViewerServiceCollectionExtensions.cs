using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Surface.Blazor.Configuration;

/// <summary>Blazor viewer shell (ADR-0099 B3). Planet Host calls this + host-specific services.</summary>
public static class BlazorViewerServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecBlazorViewerShell(this IServiceCollection services)
    {
        services.AddArchSpecViewerPlatform();
        services.AddRazorComponents()
            .AddInteractiveServerComponents();
        return services;
    }
}
