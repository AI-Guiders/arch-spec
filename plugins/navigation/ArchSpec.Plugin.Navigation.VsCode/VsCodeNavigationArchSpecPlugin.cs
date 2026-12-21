using ArchSpec.Abstractions.Navigation;
using ArchSpec.Abstractions.Plugins;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Plugin.Navigation.VsCode;

public sealed class VsCodeNavigationArchSpecPlugin : IArchSpecPlugin
{
    public string Id => "nav_vscode";
    public string DisplayName => "VS Code code navigation";
    public PluginTier Tier => PluginTier.Extended;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ICodeLocationResolver, CodeLocationResolver>();
        services.AddSingleton<ICodeNavigator, VsCodeNavigator>();
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
    }
}
