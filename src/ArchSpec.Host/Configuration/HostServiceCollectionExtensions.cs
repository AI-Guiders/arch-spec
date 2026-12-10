using ArchSpec.Surface.Blazor.Services;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Compiler.Contract;
using ArchSpec.Composition.Plugins.Builtins;
using ArchSpec.Host.Services.Abstractions;
using ArchSpec.Host.Services.Git;
using ArchSpec.Host.Services;
using ArchSpec.Host.Services.Settings;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchSpec.Host.Configuration;

public static class HostServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecHostInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<IReportCompiler>(ArchSpecLanguageBuiltinPlugin.Instance);
        services.TryAddSingleton<IArchSpecTomlLoader, ArchSpecTomlLoader>();
        services.TryAddSingleton<IHostPathResolver, HostPathResolver>();
        services.TryAddSingleton<IHostSettingsOverlay, HostSettingsOverlayService>();
        services.TryAddSingleton<IGitCatalogSynchronizer, GitCatalogSynchronizer>();
        services.TryAddSingleton<IHostDatabaseInitializer, HostDatabaseInitializer>();
        services.TryAddSingleton<IHostBootstrap, HostBootstrapService>();
        services.TryAddSingleton<IViewerRuntimeContext, ViewerRuntimeContextAdapter>();
        return services;
    }
}
