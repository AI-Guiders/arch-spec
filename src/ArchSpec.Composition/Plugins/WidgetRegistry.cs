using ArchSpec.Visualization;

namespace ArchSpec.Composition.Plugins;

/// <summary>
/// Generic UI widget component registry (<c>widgetId -&gt; Type</c>), independent of any domain model.
/// </summary>
public sealed class WidgetRegistry(ArchSpecContributorRegistry contributors)
    : IWidgetComponentResolver
{
    private readonly IReadOnlyDictionary<string, Type> _components = contributors.WidgetComponents;
    private readonly ArchSpecContributorRegistry _contributors = contributors;

    public Type ResolveComponentType(string? widgetId)
    {
        var normalized = string.IsNullOrWhiteSpace(widgetId)
            ? "combobox"
            : widgetId.Trim().ToLowerInvariant();

        if (_components.TryGetValue(normalized, out var componentType))
        {
            return componentType;
        }

        return (_components.TryGetValue("combobox", out var fallback) ? fallback : null)
            ?? throw new InvalidOperationException($"No widget component registered for '{normalized}'.");
    }

    public bool IsKnownWidget(string? widgetId) =>
        string.IsNullOrWhiteSpace(widgetId) ||
        _contributors.Widgets.ContainsKey(widgetId);
}
