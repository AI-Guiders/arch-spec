using ArchSpec.Abstractions.Plugins;
using ArchSpec.Visualization;
using Microsoft.JSInterop;

namespace ArchSpec.Surface.Blazor.Composition;

public sealed class ArchSpecActionDispatcher(
    IEnumerable<IArchSpecActionHandler> handlers,
    IJSRuntime js)
{
    private readonly IReadOnlyDictionary<string, IArchSpecActionHandler> _handlers =
        handlers.ToDictionary(x => x.ActionId, StringComparer.OrdinalIgnoreCase);

    public async Task<ArchSpecActionOutcome> ExecuteAsync(
        string actionId,
        CardRenderResult card,
        IReadOnlyDictionary<string, string> args,
        CancellationToken cancellationToken = default)
    {
        if (!_handlers.TryGetValue(actionId, out var handler))
        {
            return new ArchSpecActionOutcome();
        }

        var context = new ArchSpecActionContext(card.Id, card.Title, null);
        var outcome = await handler.ExecuteAsync(context, args, cancellationToken).ConfigureAwait(false);
        try
        {
            if (outcome.Kind is ArchSpecActionOutcomeKind.DownloadText &&
                !string.IsNullOrWhiteSpace(outcome.TextContent))
            {
                await js.InvokeVoidAsync(
                    "archspecDownload.downloadText",
                    cancellationToken,
                    outcome.FileName ?? "export.txt",
                    outcome.TextContent,
                    outcome.MimeType ?? "text/plain;charset=utf-8").ConfigureAwait(false);
            }
            else if (outcome.Kind is ArchSpecActionOutcomeKind.DownloadBase64 &&
                     !string.IsNullOrWhiteSpace(outcome.TextContent))
            {
                await js.InvokeVoidAsync(
                    "archspecDownload.downloadBase64",
                    cancellationToken,
                    outcome.FileName ?? "export.bin",
                    outcome.TextContent,
                    outcome.MimeType ?? "application/octet-stream").ConfigureAwait(false);
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (TaskCanceledException)
        {
        }

        return outcome;
    }
}
