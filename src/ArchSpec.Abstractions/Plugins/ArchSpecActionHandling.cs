namespace ArchSpec.Abstractions.Plugins;

public sealed record ArchSpecTableData(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record ArchSpecActionContext(
    string CardId,
    string CardTitle,
    ArchSpecTableData? Table);

public enum ArchSpecActionOutcomeKind
{
    None,
    DownloadText,
    DownloadBase64,
    RefreshCard,
}

public sealed record ArchSpecActionOutcome(
    ArchSpecActionOutcomeKind Kind = ArchSpecActionOutcomeKind.None,
    string? FileName = null,
    string? TextContent = null,
    string? MimeType = null,
    string? RefreshCardId = null);

public interface IArchSpecActionHandler
{
    string ActionId { get; }

    ValueTask<ArchSpecActionOutcome> ExecuteAsync(
        ArchSpecActionContext context,
        IReadOnlyDictionary<string, string> args,
        CancellationToken cancellationToken = default);
}
