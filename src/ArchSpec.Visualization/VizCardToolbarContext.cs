using Microsoft.AspNetCore.Components;

namespace ArchSpec.Visualization;

public sealed class VizCardToolbarContext
{
    public required CardRenderResult Card { get; init; }

    public required EventCallback<CardActionRequest> OnCardAction { get; init; }
}
