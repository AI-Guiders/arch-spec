using ArchSpec.Abstractions.Data;

namespace ArchSpec.Abstractions.Plugins;

/// <summary>Display table for action handlers (copy/export). Rows carry the formatted display
/// strings; TypedRows/ColumnKinds ride parallel for typed exports (xlsx numbers) — ADR-0079 §3.</summary>
public sealed record ArchSpecTableData(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyList<IReadOnlyList<DashValue>>? TypedRows = null,
    IReadOnlyList<DashPrimitiveKind>? ColumnKinds = null);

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
