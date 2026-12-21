using Microsoft.AspNetCore.Components;

namespace ArchSpec.Visualization;

public sealed class CardVizRenderContext
{
    public required CardRenderResult Card { get; init; }

    public EventCallback<CardActionRequest> OnCardAction { get; init; }
}
