using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Visualization;
using ArchSpec.Plugin.Visualization.Mermaid.Components.Mermaid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Plugin.Visualization.Mermaid.Plugins;

public sealed class MermaidVizBackend : IVizPlugin
{
    public string Id => VizPluginIds.Mermaid;

    public string DataFamily => "graph";
}

public sealed class MermaidVizArchSpecPlugin : VizArchSpecPluginBase
{
    public override string Id => "viz_mermaid";

    public override string DisplayName => "Mermaid ELK diagram renderer";

    protected override string RendererId => VizPluginIds.Mermaid;

    protected override string RendererDisplayName => "Mermaid";

    protected override Type CardVizComponentType => typeof(MermaidCardViz);

    protected override Type? PluginHeadComponentType => typeof(MermaidVizHead);

    protected override Type? PluginScriptsComponentType => typeof(MermaidVizScripts);

    protected override IVizPlugin CreateBackend() => new MermaidVizBackend();

    public override void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        base.ConfigureServices(services, configuration);
    }

    public override void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        base.RegisterContributors(registry);
        registry.AddDiagramKind(new DiagramKindContributorDescriptor(
            Id,
            "mermaid",
            "graph",
            SupportsTopLimit: false,
            ["diagram", "palette"]));
    }
}
