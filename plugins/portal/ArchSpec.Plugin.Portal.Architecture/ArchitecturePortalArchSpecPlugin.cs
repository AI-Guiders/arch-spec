using ArchSpec.Abstractions.Plugins;
using ArchSpec.Plugin.Portal.Architecture.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Radzen;

namespace ArchSpec.Plugin.Portal.Architecture;

public sealed class ArchitecturePortalArchSpecPlugin : IArchSpecPlugin
{
    public string Id => "portal_architecture";
    public string DisplayName => "Architecture Portal";
    public PluginTier Tier => PluginTier.Core;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddRadzenComponents();
        services.AddSingleton<ArchitecturePortalService>();
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
    }
}
