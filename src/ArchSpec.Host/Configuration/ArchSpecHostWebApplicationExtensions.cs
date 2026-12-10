using ArchSpec.Host.Components;
using ArchSpec.Host.Endpoints;
using ArchSpec.Host.Middleware;
using ArchSpec.Surface.Blazor;
using ArchSpec.Surface.Blazor.Configuration;

namespace ArchSpec.Host.Configuration;

public static class ArchSpecHostWebApplicationExtensions
{
    public static WebApplication UseArchSpecHost(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
        }

        var urlsEnv = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? string.Empty;
        if (urlsEnv.Contains("https://", StringComparison.OrdinalIgnoreCase))
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseMiddleware<ArchSpecAccessMiddleware>();
        app.UseMiddleware<ArchSpecClientIdMiddleware>();
        app.UseArchSpecBlazorViewerFoundation();

        app.MapAccessEndpoints();
        app.MapCatalogSyncEndpoints();
        app.MapPluginEndpoints();

        var contributorRegistry = app.Services.GetRequiredService<ArchSpec.Composition.Plugins.ArchSpecContributorRegistry>();

        // One source of truth for routable assemblies: the core viewer surface plus every loaded
        // plugin's assembly. The client-side <Router> reads the same set (Components/Routes.razor),
        // so the two routers cannot drift — a plugin-owned @page is routable on both sides.
        var componentAssemblies = new HashSet<System.Reflection.Assembly>
        {
            typeof(SurfaceAssemblyMarker).Assembly,
        };
        componentAssemblies.UnionWith(contributorRegistry.ComponentAssemblies);

        app.MapArchSpecBlazorViewer<App>(componentAssemblies.ToArray());

        app.MapDevEndpoints();

        return app;
    }
}
