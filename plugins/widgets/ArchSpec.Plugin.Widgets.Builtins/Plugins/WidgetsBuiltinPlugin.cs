using ArchSpec.Abstractions.Plugins;
using ArchSpec.Plugin.Widgets.Builtins.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Plugin.Widgets.Builtins.Plugins;

public sealed class WidgetsBuiltinPlugin : IArchSpecPlugin
{
    public string Id => "widgets_builtin";

    public string DisplayName => "Built-in UI selection widgets";

    public PluginTier Tier => PluginTier.Core;

    public Type? HeadComponent => typeof(WidgetsBuiltinsHead);

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        registry.RegisterPluginComponent(
            ArchSpecPluginComponents.Widget,
            typeof(WidgetHost));

        Register(registry, "combobox", typeof(ComboboxWidget));
        Register(registry, "select", typeof(SelectWidget));
        Register(registry, "chips", typeof(ChipsWidget));
    }

    private static void Register(
        IArchSpecContributorRegistry registry,
        string widgetId,
        Type componentType)
    {
        registry.AddWidget(new WidgetContributorDescriptor("widgets_builtin", widgetId, "selector", "values", "cascade"));
        registry.RegisterWidgetComponent(widgetId, componentType);
    }
}
