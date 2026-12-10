using ArchSpec.Execution.Runtime;

namespace ArchSpec.Surface.Blazor.Services.Presentation;

public interface ICardCellDrillState
{
    CardCellDrillOverlay? Get(string cardId);

    void Set(string cardId, CardCellDrillOverlay overlay);

    void Clear(string cardId);
}
