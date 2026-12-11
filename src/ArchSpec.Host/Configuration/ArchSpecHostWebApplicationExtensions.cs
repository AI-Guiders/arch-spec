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
        app.UseArchSpecBlazorViewerFoundation();

        app.MapAccessEndpoints();
        app.MapPluginEndpoints();

        var contributorRegistry = app.Services.GetRequiredService<ArchSpec.Composition.Plugins.ArchSpecContributorRegistry>();
        var componentAssemblies = new HashSet<System.Reflection.Assembly>
        {
            typeof(SurfaceAssemblyMarker).Assembly,
        };
        componentAssemblies.UnionWith(contributorRegistry.ComponentAssemblies);

        app.MapArchSpecBlazorViewer<App>(componentAssemblies.ToArray());
        return app;
    }
}
