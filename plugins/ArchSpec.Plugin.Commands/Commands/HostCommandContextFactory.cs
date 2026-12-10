#nullable enable
using ArchSpec.Surface.Blazor.Services.Presentation;

namespace ArchSpec.Surface.Blazor.Commands;

internal static class HostCommandContextFactory
{
    public static DashboardFilterContext CreateHostOnly(
        DashboardFilterUiState uiState,
        IDashboardCultureAmbient culture) =>
        new()
        {
            ReportId = "host",
            ActiveScope = [ArchSpecCommandScope.ControlCenter],
            FilterIndex = new Dictionary<string, FilterDefinition>(StringComparer.OrdinalIgnoreCase),
            ToolbarFilterNames = [],
            CommandAliases = ArchSpec.Modeling.Parse.Document.DashboardDocumentModule.emptyCommandAliases,
            UiState = uiState,
            GetFieldOptions = _ => [],
            Culture = culture.Culture,
        };
}
