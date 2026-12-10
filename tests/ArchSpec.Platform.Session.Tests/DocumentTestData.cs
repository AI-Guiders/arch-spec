using Microsoft.FSharp.Core;

namespace ArchSpec.Platform.Session.Tests;

internal static class DocumentTestData
{
    public static DashboardDocument Create(
        string id,
        string title,
        string? connectorId,
        SqlDialect sqlDialect,
        string? diagramLibraryPath,
        PaletteDefinition? palette,
        string? colorPalette,
        LayoutDefinition layout,
        FiltersChromeDefinition filtersChrome,
        IReadOnlyList<FilterDefinition> filters,
        IReadOnlyList<string> dashboardFilters,
        IReadOnlyList<TabDefinition> tabs,
        IReadOnlyList<CardDefinition> cards)
    {
        var document = new DashboardDocument
        {
            Id = id,
            Title = title,
            ConnectorId = ToOption(connectorId),
            SqlDialect = sqlDialect,
            DiagramLibraryPath = ToOption(diagramLibraryPath),
            Palette = ToOption(palette),
            ColorPalette = ToOption(colorPalette),
            Layout = layout,
            FiltersChrome = filtersChrome,
            CardsChrome = FSharpOption<CardsChromeDefinition>.None,
            Filters = filters,
            DashboardFilters = dashboardFilters,
            Tabs = tabs,
            Cards = cards,
            ToolbarBoard = FSharpOption<LayoutBoardDefinition>.None,
            ModuleExtensions = FSharpOption<ArchSpec.Modeling.Parse.Card.ModuleExtensionsDefinition>.None,
            ModuleDiagrams = FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Parse.Document.ModuleDiagramDefinition>>.None,
            ModuleChartChromePresets = FSharpOption<IReadOnlyDictionary<string, PresentationBlock>>.None,
            ModuleTooltips = FSharpOption<IReadOnlyDictionary<string, TooltipDefinition>>.None,
            Pages = FSharpOption<IReadOnlyList<ArchSpec.Modeling.Parse.Document.ReportPageDefinition>>.None,
            CommandAliases = FSharpOption<IReadOnlyDictionary<string, string>>.None,
            FormatDefaults = new ArchSpec.Modeling.Parse.Document.ReportFormatDefaults(),
            TimePolicy = FSharpOption<ArchSpec.Modeling.Parse.Document.ReportTimePolicy>.None,
            RowTypes = FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Core.RowTypeDef>>.None,
            DataFlowPath = FSharpOption<string>.None,
            DataFlow = FSharpOption<ArchSpec.Modeling.Parse.DataFlow.DataFlowModule>.None,
            ReportScopeFlow = FSharpOption<ArchSpec.Modeling.Parse.Document.ScopeFlowDefinition>.None,
            WiringGraph = ArchSpec.Modeling.Core.WiringGraphModule.empty,
        };

        // The correspondence source ([ADR-0111]): the document carries its real wiring graph,
        // exactly like the compile pipeline builds it — not an empty one.
        document.WiringGraph = ArchSpec.Modeling.Parse.Document.DocumentWiringGraphBuilder.build(document);
        return document;
    }

    private static FSharpOption<T> ToOption<T>(T? value) where T : class =>
        value is null ? FSharpOption<T>.None : FSharpOption<T>.Some(value);

    private static FSharpOption<string> ToOption(string? value) =>
        value is null ? FSharpOption<string>.None : FSharpOption<string>.Some(value);
}
