using ArchSpec.Abstractions.Plugins;
using ArchSpec.Plugin.Widgets.Builtins.Plugins;

namespace ArchSpec.Plugin.Widgets.Builtins;

public static class WidgetsBuiltinsPluginCatalog
{
    public static IReadOnlyList<IArchSpecPlugin> CreateAll() =>
    [
        new WidgetsBuiltinPlugin(),
    ];
}
