using Microsoft.AspNetCore.Components;

namespace ArchSpec.Visualization;

/// <summary>UI-only render context passed to a registered selection widget component.</summary>
public sealed class WidgetRenderContext
{
    public required string Id { get; init; }

    public string WidgetId { get; init; } = "combobox";

    public string Label { get; init; } = string.Empty;

    public bool Compact { get; init; }

    public bool Disabled { get; init; }

    public bool ShowLabel { get; init; } = true;

    public bool SingleSelect { get; init; }

    public IReadOnlyList<string> Options { get; init; } = [];

    public HashSet<string> Selected { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public EventCallback<HashSet<string>> SelectedChanged { get; init; }
}

public interface IWidgetComponentResolver
{
    Type ResolveComponentType(string? widgetId);
}
