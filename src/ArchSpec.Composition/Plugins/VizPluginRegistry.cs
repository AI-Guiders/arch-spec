using ArchSpec.Abstractions.Visualization;

namespace ArchSpec.Composition.Plugins;

/// <summary>
/// Renderer resolution per render stack: routes a diagram family or kind id to an active <see cref="IVizPlugin"/>.
/// </summary>
public sealed class VizPluginRegistry(
    IEnumerable<IVizPlugin> plugins,
    IEnumerable<IRenderStack> stacks,
    IRenderStackSettings settings)
{
    private readonly IReadOnlyDictionary<string, IVizPlugin> _byId =
        plugins.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
    private readonly IReadOnlyList<IRenderStack> _stacks = stacks.ToList();
    private readonly IRenderStackSettings _settings = settings;
    private readonly Lock _fallbackLock = new();
    private readonly HashSet<string> _announcedFallbacks = new(StringComparer.OrdinalIgnoreCase);

    public event Action<string>? SilentFallback;

    private void AnnounceFallback(string stack, string family, string? kindId, string missing, string fallback)
    {
        var key = $"{stack}|{kindId ?? family}|{missing}";
        lock (_fallbackLock)
        {
            if (!_announcedFallbacks.Add(key))
            {
                return;
            }
        }

        SilentFallback?.Invoke(
            $"AS0582 bundle.renderer_missing: the '{stack}' stack routes {(kindId is null ? family : $"kind '{kindId}'")} " +
            $"to '{missing}', but it is not an active plugin — rendering falls back to '{fallback}'. " +
            $"Add '{missing}' to the runtime bundle.");
    }

    public string Resolve(string family, string? kindId = null)
    {
        var stackName = _settings.HostStack?.Trim();
        var stack = _stacks.FirstOrDefault(s =>
            string.Equals(s.Name, stackName, StringComparison.OrdinalIgnoreCase));

        if (stack is not null)
        {
            if (!string.IsNullOrWhiteSpace(kindId) &&
                stack.KindPlugins.TryGetValue(kindId.Trim(), out var kindPick))
            {
                if (_byId.ContainsKey(kindPick))
                {
                    return kindPick;
                }

                AnnounceFallback(stack.Name, family, kindId, kindPick, VizPluginIds.Mermaid);
            }

            if (!string.IsNullOrWhiteSpace(family) &&
                stack.FamilyPlugins.TryGetValue(family.Trim(), out var pick))
            {
                if (_byId.ContainsKey(pick))
                {
                    return pick;
                }

                AnnounceFallback(stack.Name, family, kindId, pick, VizPluginIds.Mermaid);
            }
        }

        if (!string.IsNullOrWhiteSpace(kindId) && _byId.ContainsKey(kindId.Trim()))
        {
            return kindId.Trim();
        }

        if (_byId.ContainsKey(VizPluginIds.Mermaid))
        {
            return VizPluginIds.Mermaid;
        }

        var byFamily = _byId.Values.FirstOrDefault(p =>
            string.Equals(p.DataFamily, family, StringComparison.OrdinalIgnoreCase));
        if (byFamily is not null)
        {
            return byFamily.Id;
        }

        return _byId.Keys.FirstOrDefault()
            ?? throw new InvalidOperationException($"No viz plugin registered for family '{family}' / kind '{kindId}'.");
    }
}
