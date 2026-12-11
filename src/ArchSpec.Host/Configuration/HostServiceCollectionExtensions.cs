using ArchSpec.Abstractions.Hosting;
using ArchSpec.Host.Services;
using ArchSpec.Host.Services.Abstractions;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchSpec.Host.Configuration;

public static class HostServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecHostInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<IArchSpecTomlLoader, ArchSpecTomlLoader>();
        services.TryAddSingleton<IHostBootstrap, HostBootstrapService>();
        services.TryAddSingleton<IViewerRuntimeContext, ViewerRuntimeContextAdapter>();
        return services;
    }
}
