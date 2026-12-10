
namespace ArchSpec.Viz;

public interface IOnClickInteractionService
{
    ShowSelectionEffect? ResolveShowEffect(ArchSpec.Modeling.Parse.Card.CardClickBehaviour? behaviour);

    bool HasNavigationEffects(ArchSpec.Modeling.Parse.Card.CardClickBehaviour? behaviour);

    IEnumerable<CardClickEffect> ExpandClickEffects(
        IEnumerable<ArchSpec.Modeling.Parse.Card.CardClickEffect> effects);
}
