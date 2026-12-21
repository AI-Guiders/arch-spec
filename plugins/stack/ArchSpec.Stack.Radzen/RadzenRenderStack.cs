using AIGuiders.UI.Web.Blazor.Radzen;
using AIGuiders.UI.Web.Blazor.Radzen.Components;
using ArchSpec.Abstractions.Visualization;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Stack.Radzen;

public sealed class RadzenStackControlsSpecification : IRenderStackControlsSpecification
{
    public Type ViewSwitchComponent => typeof(RadzenCardViewSwitch);

    public Type ButtonComponent => typeof(RadzenCardButton);

    public Type SidebarComponent => typeof(RadzenSidebar);

    public Type TabBarComponent => typeof(RadzenTabBar);

    public bool UsesSidebarNavigation => true;

    public Type SelectorComponent => typeof(RadzenSelectorValues);
}

public sealed class RadzenRenderStack : IRenderStack
{
    public string Name => "radzen";

    public IReadOnlyDictionary<string, string> FamilyPlugins { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> KindPlugins { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["mermaid"] = VizPluginIds.Mermaid,
        };

    public IReadOnlyList<ViewerTheme> Themes { get; } =
        RadzenColorSchemes.All.Select(t => new ViewerTheme(t.Token, t.Label)).ToArray();

    public string DefaultThemeToken => RadzenColorSchemes.DefaultToken;

    public Type? HeadComponent => typeof(RadzenStackHead);

    public Type? ScriptsComponent => typeof(RadzenStackScripts);

    public IRenderStackControlsSpecification Controls { get; } = new RadzenStackControlsSpecification();
}

public static class RadzenStackServiceCollectionExtensions
{
    public static IServiceCollection AddRadzenRenderStack(this IServiceCollection services) =>
        services.AddSingleton<IRenderStack, RadzenRenderStack>();
}
