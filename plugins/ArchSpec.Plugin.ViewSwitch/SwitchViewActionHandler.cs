using ArchSpec.Abstractions.Plugins;

namespace ArchSpec.Plugin.ViewSwitch;

public sealed class SwitchViewActionHandler(ICardViewState viewState) : IArchSpecActionHandler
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
