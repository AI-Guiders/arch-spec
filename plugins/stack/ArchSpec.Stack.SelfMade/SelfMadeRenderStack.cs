using ArchSpec.Abstractions.Viz;
using ArchSpec.Stack.SelfMade.Components;

namespace ArchSpec.Stack.SelfMade;

/// <summary>Complete UI controls specification for the SelfMade render stack.</summary>
public sealed class SelfMadeStackControlsSpecification : IRenderStackControlsSpecification
{
    public Type ViewSwitchComponent => typeof(SelfMadeCardViewSwitch);

    public Type ButtonComponent => typeof(SelfMadeCardButton);

    public Type SidebarComponent => typeof(SelfMadeSidebar);

    public Type TabBarComponent => typeof(SelfMadeTabBar);

    public bool UsesSidebarNavigation => false;

    public Type SelectorComponent => typeof(SelfMadeSelectorValues);
}

/// <summary>SelfMade render stack: clean architectural surface without BI chart libraries.</summary>
public sealed class SelfMadeRenderStack : IRenderStack
{
    public string Name => "selfmade";

    public IReadOnlyDictionary<string, string> FamilyPlugins { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> KindPlugins { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["mermaid"] = VizPluginIds.Mermaid,
        };

    public Type? HeadComponent => typeof(SelfMadeStackHead);

    public IRenderStackControlsSpecification Controls { get; } = new SelfMadeStackControlsSpecification();
}
