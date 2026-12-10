using ArchSpec.Abstractions.Plugins;
using ArchSpec.Composition.Plugins;
using ArchSpec.Viz;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchSpec.Surface.Blazor.Composition;

/// <summary>UI-binding registries and the session dispatcher, built from the kernel's component maps (ADR-0117).</summary>
public static class SurfaceCompositionServices
{
    /// <summary>Auto-discovers and registers vertical UI plugins (`ArchSpec.Plugin.*`) from loaded assemblies (ADR-0117 / ADR-0077).</summary>
    public static void RegisterBuiltInPlugins(
        ArchSpecContributorRegistry registry,
        IServiceCollection services,
        IConfiguration configuration,
        Action<IArchSpecPlugin> onPluginRegistered)
    {
        void Register(IArchSpecPlugin plugin)
        {
            if (registry.ContainsPlugin(plugin.Id))
            {
                return;
            }

            plugin.ConfigureServices(services, configuration);
            registry.RegisterPlugin(plugin);
            onPluginRegistered(plugin);
        }

        // Ensure core builtin UI plugin assemblies and stacks referenced by the surface/kernel are loaded into AppDomain.
        _ = typeof(ArchSpec.Plugin.Viz.Builtins.Plugins.VizBuiltinsPluginCatalog).Assembly;
        _ = typeof(ArchSpec.Plugin.Filter.Builtins.FilterBuiltinsPluginCatalog).Assembly;

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name ?? string.Empty;
            if (!name.StartsWith("ArchSpec.Plugin.", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var type in assembly.GetExportedTypes())
            {
                if (!type.IsAbstract &&
                    typeof(IArchSpecPlugin).IsAssignableFrom(type) &&
                    type.GetConstructor(Type.EmptyTypes) is not null &&
                    Activator.CreateInstance(type) is IArchSpecPlugin plugin)
                {
                    Register(plugin);
                }
            }
        }
    }

    public static void RegisterComponentRegistries(IServiceCollection services, ArchSpecContributorRegistry registry)
    {
        var cardVizComponents = new CardVizComponentRegistry();
        foreach (var (rendererId, componentType) in registry.VizComponents)
        {
            cardVizComponents.Register(rendererId, componentType);
        }

        services.AddSingleton(cardVizComponents);
        services.AddSingleton<ICardVizComponentResolver>(cardVizComponents);

        var toolbars = new VizCardToolbarRegistry();
        foreach (var (rendererId, componentType) in registry.VizToolbars)
        {
            toolbars.Register(rendererId, componentType);
        }

        services.AddSingleton(toolbars);

        var filterWidgetComponents = new FilterWidgetComponentRegistry();
        foreach (var (widgetId, componentType) in registry.FilterWidgetComponents)
        {
            filterWidgetComponents.Register(widgetId, componentType);
        }

        services.AddSingleton(filterWidgetComponents);
        services.AddScoped<ArchSpecActionDispatcher>();
    }
}
