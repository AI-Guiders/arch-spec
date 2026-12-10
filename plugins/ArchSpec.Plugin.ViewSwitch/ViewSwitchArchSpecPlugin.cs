using ArchSpec.Abstractions.Plugins;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Plugin.ViewSwitch;

public sealed class ViewSwitchArchSpecPlugin : IArchSpecPlugin
{
    public string Id => "card_views";

    public string DisplayName => "Card diagram view switch";

    public PluginTier Tier => PluginTier.Extended;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IArchSpecActionHandler, SwitchViewActionHandler>();
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        registry.AddExtensionBlock(new ExtensionBlockContributorDescriptor(
            Id,
            "views",
            ["Card"],
            ["label", "diagram", "default", "widget"]));

        registry.AddCardChrome(new CardChromeContributorDescriptor(
            Id,
            "views",
            CardChromeRenderKind.ViewSwitch,
            "switch_view"));

        registry.AddActionHandler(new ActionHandlerDescriptor(
            Id,
            "switch_view",
            "Switch card diagram view"));
    }
}
