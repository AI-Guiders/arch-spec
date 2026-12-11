using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Surface.Blazor.Configuration;

/// <summary>Blazor viewer shell.</summary>
public static class BlazorViewerServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecBlazorViewerShell(this IServiceCollection services)
    {
        services.AddRazorComponents()
            .AddInteractiveServerComponents();
        return services;
    }
}
