using ArchSpec.Abstractions.Plugins;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Composition.Plugins.Builtins;

public sealed class CardViewsBuiltinPlugin : IArchSpecPlugin
{
    public string Id => "card_views";

    public string DisplayName => "Card diagram view switch";

    public PluginTier Tier => PluginTier.Core;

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

internal sealed class SwitchViewActionHandler(ICardViewState viewState) : IArchSpecActionHandler
{
    public string ActionId => "switch_view";

    public ValueTask<ArchSpecActionOutcome> ExecuteAsync(
        ArchSpecActionContext context,
        IReadOnlyDictionary<string, string> args,
        CancellationToken cancellationToken = default)
    {
        if (!args.TryGetValue("view", out var viewId) || string.IsNullOrWhiteSpace(viewId))
        {
            return ValueTask.FromResult(new ArchSpecActionOutcome());
        }

        viewState.SetActiveView(context.CardId, viewId);
        return ValueTask.FromResult(new ArchSpecActionOutcome(
            Kind: ArchSpecActionOutcomeKind.RefreshCard,
            RefreshCardId: context.CardId));
    }
}
