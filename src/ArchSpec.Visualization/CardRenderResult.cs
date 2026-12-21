using ArchSpec.Abstractions.Visualization;

namespace ArchSpec.Visualization;

public sealed record CardRenderResult(
    string Id,
    string Title,
    string DiagramKind,
    string RenderPluginId,
    string MermaidText,
    string? Palette = null,
    IReadOnlyList<ArchboardInteractionRule>? Interactions = null,
    string? Error = null);
