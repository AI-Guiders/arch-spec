using ArchSpec.Abstractions.Connectors;
using ArchSpec.Abstractions.Data;
using ArchSpec.Abstractions.Query;
using ArchSpec.Execution.Runtime;
using ArchSpec.Execution.Bootstrap;
using ArchSpec.Execution.Runtime.Platform;
using Xunit;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Execution.Compilation.Tests;

public sealed class ReportSpecBootstrapTests
{
    private sealed class FakeConnector : IDataSourceConnector
    {
        public string Id => "fake";

        public Task<IReadOnlyList<string>> QueryDistinctStringsAsync(string sql, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        public Task<TypedRowBatch> QueryAsync(CompiledQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeResolver : IReportConnectorResolver
    {
        public IDataSourceConnector Resolve(string runtimeConfigPath, string? connectorId) => new FakeConnector();
    }

    private sealed class FakePaths : IReportRuntimePaths
    {
        public string ResolveRuntimeConfigPath(string specFullPath, string specText, string defaultSpecDirectory) =>
            Path.Combine(defaultSpecDirectory, "fake-runtime.toml");
    }

    private sealed class FakeParseOptions : IReportParseOptionsSource
    {
        public ArchSpecParseOptions CreateOptions() => new();
    }

    private sealed class FakeEnv : IReportBootstrapEnvironment
    {
        public string DefaultSpecDirectory { get; init; } = "";
    }

    private sealed class FakeFieldCache : IReportFieldOptionsCache
    {
        public Task<IReadOnlyList<string>> GetOrLoadAsync(
            string cacheKey,
            Func<CancellationToken, Task<IReadOnlyList<string>>> loader,
            CancellationToken cancellationToken = default) =>
            loader(cancellationToken);
    }

    private sealed class StubCompiler : IReportCompiler
    {
        public ReportCompileResult Compile(string text, string? specDirectory) =>
            Compile(text, specDirectory, new ArchSpecParseOptions());

        public ReportCompileResult Compile(string text, string? specDirectory, ArchSpecParseOptions parseOptions)
        {
            var doc = new DashboardDocument
            {
                Id = "demo",
                Title = "Demo",
                ConnectorId = Microsoft.FSharp.Core.FSharpOption<string>.Some("fake"),
                SqlDialect = SqlDialect.TSql,
                DiagramLibraryPath = Microsoft.FSharp.Core.FSharpOption<string>.None,
                Palette = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Palette.PaletteDocument>.None,
                ColorPalette = Microsoft.FSharp.Core.FSharpOption<string>.None,
                Layout = new LayoutDefinition { Columns = 12 },
                FiltersChrome = new FiltersChromeDefinition(),
                CardsChrome = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Card.CardsChromeDefinition>.None,
                Filters = [],
                DashboardFilters = [],
                Tabs = [],
                Cards = [],
                ToolbarBoard = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Layout.LayoutBoardDefinition>.None,
                ModuleExtensions = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Card.ModuleExtensionsDefinition>.None,
                ModuleDiagrams = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Parse.Document.ModuleDiagramDefinition>>.None,
                ModuleChartChromePresets = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Parse.Presentation.PresentationBlock>>.None,
                ModuleTooltips = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, TooltipDefinition>>.None,
                Pages = Microsoft.FSharp.Core.FSharpOption<IReadOnlyList<ArchSpec.Modeling.Parse.Document.ReportPageDefinition>>.None,
                CommandAliases = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, string>>.None,
                FormatDefaults = new ReportFormatDefaults(),
                TimePolicy = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Document.ReportTimePolicy>.None,
                RowTypes = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Core.RowTypeDef>>.None,
                DataFlowPath = Microsoft.FSharp.Core.FSharpOption<string>.None,
                DataFlow = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.DataFlow.DataFlowModule>.None,
                ReportScopeFlow = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Document.ScopeFlowDefinition>.None,
                WiringGraph = ArchSpec.Modeling.Parse.Document.DocumentWiringGraphBuilder.build(
                    new DashboardDocument
                    {
                        Id = "demo",
                        Title = "Demo",
                        ConnectorId = Microsoft.FSharp.Core.FSharpOption<string>.Some("fake"),
                        SqlDialect = SqlDialect.TSql,
                        DiagramLibraryPath = Microsoft.FSharp.Core.FSharpOption<string>.None,
                        Palette = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Palette.PaletteDocument>.None,
                        ColorPalette = Microsoft.FSharp.Core.FSharpOption<string>.None,
                        Layout = new LayoutDefinition { Columns = 12 },
                        FiltersChrome = new FiltersChromeDefinition(),
                        CardsChrome = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Card.CardsChromeDefinition>.None,
                        Filters = [],
                        DashboardFilters = [],
                        Tabs = [],
                        Cards = [],
                        ToolbarBoard = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Layout.LayoutBoardDefinition>.None,
                        ModuleExtensions = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Card.ModuleExtensionsDefinition>.None,
                        ModuleDiagrams = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Parse.Document.ModuleDiagramDefinition>>.None,
                        ModuleChartChromePresets = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Parse.Presentation.PresentationBlock>>.None,
                        ModuleTooltips = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, TooltipDefinition>>.None,
                        Pages = Microsoft.FSharp.Core.FSharpOption<IReadOnlyList<ArchSpec.Modeling.Parse.Document.ReportPageDefinition>>.None,
                        CommandAliases = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, string>>.None,
                        FormatDefaults = new ReportFormatDefaults(),
                        TimePolicy = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Document.ReportTimePolicy>.None,
                        RowTypes = Microsoft.FSharp.Core.FSharpOption<IReadOnlyDictionary<string, ArchSpec.Modeling.Core.RowTypeDef>>.None,
                        DataFlowPath = Microsoft.FSharp.Core.FSharpOption<string>.None,
                        DataFlow = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.DataFlow.DataFlowModule>.None,
                        ReportScopeFlow = Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Document.ScopeFlowDefinition>.None,
                        WiringGraph = ArchSpec.Modeling.Core.WiringGraphModule.empty,
                    }),
            };
            return new ReportCompileResult(doc, []);
        }

        public string? ReadRuntimePath(string text) => "demo.toml";

        public ArchSpec.Modeling.Parse.Host.HostDocument ParseHost(string text, string? specDirectory = null) =>
            throw new NotSupportedException();

        public ArchSpec.Modeling.Parse.Host.HostDocument ParseHostFile(string path) =>
            throw new NotSupportedException();

        public ArchSpec.Modeling.Parse.Catalog.CatalogDocument ParseCatalog(string text) =>
            throw new NotSupportedException();

        public ArchSpec.Modeling.Parse.Catalog.CatalogDocument ParseCatalogFile(string path) =>
            throw new NotSupportedException();

        public ArchSpec.Modeling.Parse.Runtime.RuntimeDocument ParseRuntime(string text) =>
            throw new NotSupportedException();

        public ArchSpec.Modeling.Parse.Layout.LayoutBoardDefinition ParseLayout(string text) =>
            throw new NotSupportedException();

        public string? TryDiscoverHostSpecPath(string directory, bool skipLocalConfig = false) =>
            null;

        public string ReadEmbeddedUnit(string logicalPath) =>
            string.Empty;
    }

    [Fact]
    public async Task Bootstrap_uses_compiler_and_connector_resolver()
    {
        const string text = """
            module dashboard demo
                runtime
                    manifest = "demo.toml"
                end runtime
            end dashboard
            """;
        var bootstrap = new ReportSpecBootstrap(
            new StubCompiler(),
            new FakePaths(),
            new FakeResolver(),
            new FakeParseOptions(),
            new FakeEnv { DefaultSpecDirectory = Path.GetTempPath() },
            new ReportFieldOptionsLoader(new FakeFieldCache(), Microsoft.Extensions.Logging.Abstractions.NullLogger<ReportFieldOptionsLoader>.Instance));

        var dir = Path.Combine(Path.GetTempPath(), "archspec-bootstrap-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "x.archspec");
        await File.WriteAllTextAsync(path, text);

        var result = await bootstrap.LoadFromTextAsync(
            text,
            path,
            "test",
            options: new ReportLoadOptions { LoadFieldOptions = false });

        Assert.Equal("demo", result.Document.Id);
        Assert.Equal("fake", result.Connector.Id);
        Assert.Equal("test", result.SourceLabel);
    }
}
