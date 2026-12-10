#nullable enable

using ArchSpec.Abstractions.Plugins;
using ArchSpec.Host.Endpoints;
using ArchSpec.Plugin.Commands.Components;
using ArchSpec.Surface.Blazor.Commands;
using ArchSpec.Surface.Blazor.Commands.Constructors;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Plugin.Commands;

/// <summary>
/// Vertical slice plugin for the ArchSpec Command Plane (CCL bar, Ctrl+K palette, target highlights, and HTTP endpoints).
/// Isolates all <c>AIGuiders.Platform.*CommandPlane*</c> and GDL catalog emit dependencies outside <c>ArchSpec.Surface.Blazor</c> and <c>ArchSpec.Host</c>.
/// </summary>
public sealed class CommandsArchSpecPlugin : IArchSpecPlugin, IArchSpecEndpointContributor
{
    public const string PluginId = "command_bar";

    public string Id => PluginId;

    public string DisplayName => "ArchSpec Command Bar & Palette";

    public PluginTier Tier => PluginTier.Extended;

    public Type? ScriptsComponent => typeof(CommandsScripts);

    public CommandsArchSpecPlugin()
    {
        ArchSpec.Modeling.Parse.Document.UnitSource.registerEmbeddedUnits(
            [Tuple.Create("stdlib/commands/dash.commands.as", DashCatalog.ReadEmbeddedCommandsText())]);
    }

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ArchSpecCommandPluginRegistry>();
        services.AddScoped<DashboardSlashConstructorHost>();
        services.AddScoped<DashboardCommandSession>();
        services.AddScoped<ICommandTargetHighlighter>(sp => sp.GetRequiredService<DashboardCommandSession>());
        services.AddScoped<DashboardCommandExecutor>();
        services.AddScoped<DashboardFilterCommandService>();
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        registry.RegisterPluginComponent(
            ArchSpecPluginComponents.HostCommandBar,
            typeof(HostCommandBar));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDashboardCommandEndpoints();
}
