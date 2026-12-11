using ArchSpec.Abstractions.Plugins;
using ArchSpec.Composition.Plugins;
using ArchSpec.Host.Configuration;
using ArchSpec.Surface.Blazor.Composition;
using ArchSpec.Surface.Blazor.Services.Presentation;

namespace ArchSpec.Host.Plugins;

public static class ArchSpecPluginLoader
{
    public static ArchSpecPluginManifest LoadManifest(ArchSpecTomlRoot toml) =>
        new()
        {
            ActiveBundle = string.IsNullOrWhiteSpace(toml.Plugins.ActiveBundle)
                ? "standard"
                : toml.Plugins.ActiveBundle,
            Bundles = toml.Plugins.Bundles
                .Select(x => new ArchSpecBundleDefinition
                {
                    Name = x.Name,
                    Plugins = x.Plugins,
                })
                .ToList(),
            Plugins = toml.Plugins.Load
                .Select(x => new ArchSpecPluginLoadEntry
                {
                    Id = x.Id,
                    Assembly = x.Assembly,
                    Tier = ParseTier(x.Tier),
                })
                .ToList(),
        };

    public static ArchSpecContributorRegistry RegisterPlugins(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        ArchSpecPluginManifest manifest,
        ILogger? logger = null)
    {
        var kernel = ArchSpecPluginComposition.Compose(
            services,
            configuration,
            manifest,
            ResolvePluginsDirectory(environment),
            logger,
            betweenBuiltinsAndExternals: (svc, registry) =>
            {
                SurfaceCompositionServices.RegisterBuiltInPlugins(
                    registry,
                    svc,
                    configuration,
                    _ => { });
                svc.AddScoped<ICardViewState, CardViewStateService>();
                svc.AddScoped<ICardVizDisplayState, CardVizDisplayStateService>();
            });

        SurfaceCompositionServices.RegisterComponentRegistries(services, kernel.Registry);
        return kernel.Registry;
    }

    private static string? ResolvePluginsDirectory(IHostEnvironment environment)
    {
        var baseDir = Path.Combine(AppContext.BaseDirectory, "plugins");
        if (Directory.Exists(baseDir))
        {
            return baseDir;
        }

        var contentDir = Path.Combine(environment.ContentRootPath, "plugins");
        return Directory.Exists(contentDir) ? contentDir : null;
    }

    private static PluginTier ParseTier(string? raw) =>
        raw?.ToLowerInvariant() switch
        {
            "core" => PluginTier.Core,
            "product" => PluginTier.Product,
            _ => PluginTier.Extended,
        };
}
