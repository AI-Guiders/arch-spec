using ArchSpec.Abstractions.Plugins;
using ArchSpec.Compiler.Contract;
using ArchSpec.Execution.Parsing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using CatalogDocument = ArchSpec.Modeling.Parse.Catalog.CatalogDocument;
using HostDocument = ArchSpec.Modeling.Parse.Host.HostDocument;
using LayoutBoardDefinition = ArchSpec.Modeling.Parse.Layout.LayoutBoardDefinition;
using RuntimeDocument = ArchSpec.Modeling.Parse.Runtime.RuntimeDocument;

namespace ArchSpec.Composition.Plugins.Builtins;

/// <summary>
/// Built-in <c>.as</c> language &amp; compiler front-end plugin (<c>language_ds</c>):
/// registers <see cref="IReportCompiler"/> into the pipeline so that <c>.as</c> reading,
/// unit projection, and report compilation participate in the same plugin kernel as
/// connectors, diagram kinds, and viz renderers.
/// </summary>
public sealed class ArchSpecLanguageBuiltinPlugin : IArchSpecPlugin, IReportCompiler
{
    public const string PluginIdValue = "language_ds";

    public static ArchSpecLanguageBuiltinPlugin Instance { get; } = new();

    public string Id => PluginIdValue;

    public string DisplayName => "ArchSpec (.as) language & compiler front-end";

    public PluginTier Tier => PluginTier.Core;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IReportCompiler>(this);
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
    }

    public ReportCompileResult Compile(string text, string? specDirectory, ArchSpecParseOptions parseOptions) =>
        ArchSpecParser.Compile(text, specDirectory, parseOptions);

    public ReportCompileResult Compile(string text, string? specDirectory) =>
        ArchSpecParser.Compile(text, specDirectory);

    public string? ReadRuntimePath(string text) =>
        ArchSpecParser.ReadRuntimePath(text);

    public HostDocument ParseHost(string text, string? specDirectory = null) =>
        ArchSpecParser.ParseHost(text, specDirectory);

    public HostDocument ParseHostFile(string path) =>
        ArchSpecParser.ParseHostFile(path);

    public CatalogDocument ParseCatalog(string text) =>
        ArchSpecParser.ParseCatalog(text);

    public CatalogDocument ParseCatalogFile(string path) =>
        CatalogReader.ParseFile(path);

    public RuntimeDocument ParseRuntime(string text)
    {
        ArchSpecParser.EnsureModuleParsersRegistered();
        return ArchSpec.Modeling.Parse.UnitProjector.projectAs<ArchSpec.Modeling.Parse.Runtime.RuntimeDocument>(
            ArchSpec.Modeling.Parse.Syntax.ArchSpecModuleKind.Runtime,
            text,
            Microsoft.FSharp.Core.FSharpOption<string>.None);
    }

    public LayoutBoardDefinition ParseLayout(string text) =>
        ArchSpecParser.ParseLayoutFile(text);

    public string? TryDiscoverHostSpecPath(string directory, bool skipLocalConfig = false)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return null;
        }

        ArchSpecParser.EnsureModuleParsersRegistered();
        var idx = ArchSpec.Modeling.Parse.Document.UnitIndexModule.build(directory);
        var cfgOpt = ArchSpec.Modeling.Parse.Project.ArchSpecProjectLocator.tryFindConfig(
            Microsoft.FSharp.Core.FSharpOption<string>.Some(directory));
        if (Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Project.ArchSpecProjectConfig>.get_IsSome(cfgOpt) &&
            Microsoft.FSharp.Core.FSharpOption<string>.get_IsSome(cfgOpt.Value.HostId))
        {
            var explicitHostOpt = idx.TryFindUnit("host", cfgOpt.Value.HostId.Value);
            if (Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Document.UnitIndexEntry>.get_IsSome(explicitHostOpt) &&
                File.Exists(explicitHostOpt.Value.Path))
            {
                return Path.GetFullPath(explicitHostOpt.Value.Path);
            }
        }

        var hostEntry = idx.Entries.FirstOrDefault(e =>
            e.Kind is not null &&
            string.Equals(e.Kind.Value, "host", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(e.Path) &&
            (!skipLocalConfig || !Path.GetFileName(e.Path).Contains(".local.", StringComparison.OrdinalIgnoreCase)));

        return hostEntry is not null ? Path.GetFullPath(hostEntry.Path) : null;
    }

    public string ReadEmbeddedUnit(string logicalPath)
    {
        ArchSpecParser.EnsureModuleParsersRegistered();
        return ArchSpec.Modeling.Parse.Document.UnitSource.readUnit(logicalPath);
    }
}
