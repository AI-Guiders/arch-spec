namespace ArchSpec.Architecture.Render;

public sealed class ArchitectureRenderPipeline : IArchitectureRenderPipeline
{
    private readonly Dictionary<RenderFormat, IArchitectureSceneRenderer> _renderers;

    public ArchitectureRenderPipeline(IEnumerable<IArchitectureSceneRenderer> renderers)
    {
        ArgumentNullException.ThrowIfNull(renderers);
        _renderers = new Dictionary<RenderFormat, IArchitectureSceneRenderer>();
        foreach (var r in renderers)
            _renderers[r.Format] = r;
    }

    public static RenderFormat ParseFormat(string? format) =>
        (format ?? "elk").Trim().ToLowerInvariant() switch
        {
            "elk" or "mermaid" => RenderFormat.Elk,
            "abeta" or "architecture-beta" => RenderFormat.ArchitectureBeta,
            var other => throw new ArgumentException(
                $"Unknown render format '{other}'. Supported: elk (default) | abeta."),
        };

    public RenderResult Render(ArchitectureScene scene, RenderFormat format = RenderFormat.Elk)
    {
        if (!_renderers.TryGetValue(format, out var renderer))
            throw new ArgumentOutOfRangeException(nameof(format), format, $"No renderer registered for format '{format}'.");
        return renderer.Render(scene);
    }
}
