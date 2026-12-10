using ArchSpec.Abstractions.Plugins;
using ArchSpec.Plugin.Filter.Builtins.Plugins;

namespace ArchSpec.Plugin.Filter.Builtins;

public static class FilterBuiltinsPluginCatalog
{
    public static IReadOnlyList<IArchSpecPlugin> CreateAll() =>
    [
        new FilterWidgetsBuiltinPlugin(),
    ];
}
