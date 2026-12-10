using ArchSpec.Abstractions.Plugins;
using ArchSpec.Composition.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Host.Endpoints;

internal static class PluginEndpointMapper
{
    public static void MapPluginEndpoints(this WebApplication app)
    {
        var registry = app.Services.GetRequiredService<ArchSpecContributorRegistry>();
        foreach (var contributor in registry.EndpointContributors)
        {
            contributor.MapEndpoints(app);
        }
    }
}
