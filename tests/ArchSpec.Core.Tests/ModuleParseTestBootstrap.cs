using System.Runtime.CompilerServices;

namespace ArchSpec.Core.Tests;

internal static class ModuleParseTestBootstrap
{
    [ModuleInitializer]
    internal static void Init()
    {
        ArchSpec.Execution.Parsing.ArchSpecParser.EnsureModuleParsersRegistered();

        // The host default grid stand-in ([ADR-0111] §2): in unit tests there is no host, so the
        // embedded host.as drawing the host would register is registered here directly — the grid
        // default lives in ds (host.as in the host, this stand-in in tests), never in engine code.
        ArchSpec.Modeling.Parse.Layout.GridDefaultBridge.Default =
            Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Layout.LayoutDefinition>.Some(
                new ArchSpec.Modeling.Parse.Layout.LayoutDefinition { Columns = 12 });
    }
}
