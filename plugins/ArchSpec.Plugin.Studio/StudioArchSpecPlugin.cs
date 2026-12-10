#nullable enable

using ArchSpec.Abstractions.Plugins;
using ArchSpec.Plugin.Studio.Components;
using ArchSpec.Plugin.Studio.Endpoints;
using ArchSpec.Plugin.Studio.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Plugin.Studio;

/// <summary>
/// Vertical slice plugin for ArchSpec Studio (<c>id = "studio"</c>, ADR-0133):
/// provides the <c>/studio</c> authoring workspace with isolated per-author Draft Overlays,
/// <c>ArchSpec.CodeCenter</c> AST/ConceptGraph inspection, Presence badges, SHA-256 optimistic concurrency,
/// and atomic publish + Git commit integration.
/// </summary>
public sealed class StudioArchSpecPlugin : IArchSpecPlugin, IArchSpecEndpointContributor
{
    public const string PluginId = "studio";

    public string Id => PluginId;

    public string DisplayName => "ArchSpec Studio (Authoring, CodeCenter & Git)";

    public PluginTier Tier => PluginTier.Extended;

    public Type? ScriptsComponent => typeof(StudioScripts);

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<StudioPresenceTracker>();
        services.AddSingleton<StudioGitService>();
        services.AddSingleton<StudioWorkspaceService>();
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        registry.RegisterPluginComponent(
            ArchSpecPluginComponents.HostStudioLink,
            typeof(HostStudioLink));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        endpoints.MapArchSpecStudioEndpoints();
}
