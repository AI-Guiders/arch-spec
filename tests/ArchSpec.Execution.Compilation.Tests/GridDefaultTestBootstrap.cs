using System.Runtime.CompilerServices;

namespace ArchSpec.Execution.Compilation.Tests;

internal static class GridDefaultTestBootstrap
{
    [ModuleInitializer]
    internal static void Init() =>
        ArchSpec.Modeling.Parse.Layout.GridDefaultBridge.Default =
            Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.Layout.LayoutDefinition>.Some(
                new ArchSpec.Modeling.Parse.Layout.LayoutDefinition { Columns = 12 });
}
