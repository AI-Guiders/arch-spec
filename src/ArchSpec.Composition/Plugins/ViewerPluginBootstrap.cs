using ArchSpec.Abstractions.Plugins;
using ArchSpec.Composition.Plugins.Builtins;
using ArchSpec.Visualization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Composition.Plugins;

/// <summary>Core viewer plugin registration.</summary>
public static class ViewerPluginBootstrap
{
    public static void RegisterBuiltInPlugins(
        ArchSpecContributorRegistry registry,
        IServiceCollection services,
        IConfiguration configuration,
        Action<IArchSpecPlugin> onPluginRegistered)
    {
        void Register(IArchSpecPlugin plugin)
        {
            plugin.ConfigureServices(services, configuration);
            registry.RegisterPlugin(plugin);
            onPluginRegistered(plugin);
        }

        Register(new CardViewsBuiltinPlugin());
    }

    public static void RegisterViewerServices(IServiceCollection services, ArchSpecContributorRegistry registry)
    {
        services.AddSingleton<WidgetRegistry>();
        services.AddSingleton<IWidgetComponentResolver>(sp => sp.GetRequiredService<WidgetRegistry>());
        services.AddSingleton<VizPluginRegistry>();
    }
}
