using ArchSpec.Abstractions.Connectors;
using ArchSpec.Execution.Runtime;

namespace ArchSpec.Viz.Platform;

/// <summary>Platform card render port (ADR-0099 L3). Host <c>ICardRenderer</c> implements this shape.</summary>
public interface IReportCardRenderer
{
    Task<CardRenderResult> RenderAsync(
        CardDefinition card,
        DashboardDocument document,
        FilterState filters,
        IReadOnlyDictionary<string, FilterDefinition> filterIndex,
        SpecLibrary? library,
        IDataSourceConnector connector,
        string? specDirectory = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, CardSlotRenderResult>> RenderInteriorSlotsAsync(
        CardDefinition card,
        DashboardDocument document,
        FilterState filters,
        IReadOnlyDictionary<string, FilterDefinition> filterIndex,
        SpecLibrary? library,
        IDataSourceConnector connector,
        string? specDirectory = null,
        CancellationToken cancellationToken = default);
}
