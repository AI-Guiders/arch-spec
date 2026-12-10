using ArchSpec.Compiler.Contract;
using ArchSpec.Execution.Parsing;
using ArchSpec.Execution.Runtime;
using CatalogDocument = ArchSpec.Modeling.Parse.Catalog.CatalogDocument;
using ExecutionArchSpecParser = ArchSpec.Execution.Parsing.ArchSpecParser;
using HostDocument = ArchSpec.Modeling.Parse.Host.HostDocument;
using LayoutBoardDefinition = ArchSpec.Modeling.Parse.Layout.LayoutBoardDefinition;
using RuntimeDocument = ArchSpec.Modeling.Parse.Runtime.RuntimeDocument;

namespace ArchSpec.Execution.Compilation;

/// <summary>C# language &amp; compile adapter over F# <c>ArchSpecCompiler</c> and <c>UnitProjector</c> (ADR-0099 B4).</summary>
public sealed class ReportCompiler : IReportCompiler
{
    public ReportCompileResult Compile(string text, string? specDirectory, ArchSpecParseOptions parseOptions) =>
        ExecutionArchSpecParser.Compile(text, specDirectory, parseOptions);

    public ReportCompileResult Compile(string text, string? specDirectory) =>
        ExecutionArchSpecParser.Compile(text, specDirectory);

    public string? ReadRuntimePath(string text) =>
        ExecutionArchSpecParser.ReadRuntimePath(text);

    public HostDocument ParseHost(string text, string? specDirectory = null) =>
        ExecutionArchSpecParser.ParseHost(text, specDirectory);

    public HostDocument ParseHostFile(string path) =>
        ExecutionArchSpecParser.ParseHostFile(path);

    public CatalogDocument ParseCatalog(string text) =>
        ExecutionArchSpecParser.ParseCatalog(text);

    public CatalogDocument ParseCatalogFile(string path) =>
        CatalogReader.ParseFile(path);

    public RuntimeDocument ParseRuntime(string text)
    {
        ExecutionArchSpecParser.EnsureModuleParsersRegistered();
        return ArchSpec.Modeling.Parse.UnitProjector.projectAs<ArchSpec.Modeling.Parse.Runtime.RuntimeDocument>(
            ArchSpec.Modeling.Parse.Syntax.ArchSpecModuleKind.Runtime,
            text,
            Microsoft.FSharp.Core.FSharpOption<string>.None);
    }

    public LayoutBoardDefinition ParseLayout(string text) =>
        ExecutionArchSpecParser.ParseLayoutFile(text);

    public string? TryDiscoverHostSpecPath(string directory, bool skipLocalConfig = false)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return null;
        }

        ExecutionArchSpecParser.EnsureModuleParsersRegistered();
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
        ExecutionArchSpecParser.EnsureModuleParsersRegistered();
        return ArchSpec.Modeling.Parse.Document.UnitSource.readUnit(logicalPath);
    }
}
