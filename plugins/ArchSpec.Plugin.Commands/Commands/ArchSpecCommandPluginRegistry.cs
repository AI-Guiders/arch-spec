#nullable enable
using AIGuiders.Platform.Execution.CommandPlane.Commands;

namespace ArchSpec.Surface.Blazor.Commands;

/// <summary>Plugin-provided dashboard commands collected at host startup (ADR-0043 W4).</summary>
public sealed class ArchSpecCommandPluginRegistry
{
    private readonly List<IPlatformCommand<DashboardFilterContext>> _commands = [];

    public IReadOnlyList<IPlatformCommand<DashboardFilterContext>> Commands => _commands;

    public void Register(IPlatformCommand<DashboardFilterContext> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _commands.Add(command);
    }
}

/// <summary>Optional hook for plugins that ship executable dashboard commands.</summary>
public interface IArchSpecCommandPlugin
{
    void RegisterCommands(ArchSpecCommandPluginRegistry registry);
}
