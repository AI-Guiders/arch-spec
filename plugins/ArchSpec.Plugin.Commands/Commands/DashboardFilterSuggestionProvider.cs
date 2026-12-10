#nullable enable
using AIGuiders.Platform.Execution.CommandPlane;
using AIGuiders.Platform.Execution.CommandPlane.ArgSuggestions;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Viz.Platform;

using AIGuiders.Platform.IntermediateRepresentation.Command;
namespace ArchSpec.Surface.Blazor.Commands;

public sealed class DashboardFilterSuggestionProvider(
    IDashboardSession session,
    IReadOnlyList<string> toolbarFilterNames) : IArgSuggestionProvider
{
    public IReadOnlyList<CommandPickerChoice> GetSuggestions(ArgSuggestionRequest request)
    {
        if (!request.SuggestionId.StartsWith("dash.field.", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        var slashAlias = request.SuggestionId["dash.field.".Length..];
        var filterName = DashboardCommandAliasResolver.ResolveFieldFilter(
            slashAlias,
            CreateContext());
        if (filterName is null)
        {
            return [];
        }

        var options = session.GetFieldOptions(filterName);
        return options
            .Where(option => Matches(option, request.Partial))
            .Select(option => CommandPickerChoiceInterop.FromValue(option, option))
            .ToList();
    }

    static bool Matches(string option, string partial)
    {
        if (string.IsNullOrWhiteSpace(partial))
        {
            return true;
        }

        return option.Contains(partial, StringComparison.OrdinalIgnoreCase);
    }

    DashboardFilterContext CreateContext() =>
        new()
        {
            ReportId = session.Document.Id,
            ActiveScope = [ArchSpecCommandScope.Dashboard],
            FilterIndex = session.FilterIndex,
            ToolbarFilterNames = toolbarFilterNames,
            CommandAliases = session.Document.ResolvedCommandAliases,
            UiState = new Services.Presentation.DashboardFilterUiState(),
            GetFieldOptions = session.GetFieldOptions,
        };
}
