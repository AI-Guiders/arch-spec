

namespace ArchSpec.Execution.Runtime;

/// <summary>Core bridge to F# <c>Modeling.Parse.Layout.CardLayoutRefResolver</c> — the SSOT for layout ref resolution.</summary>
internal static class CardLayoutRefBridge
{
    public static string Resolve(string token, IReadOnlyList<CardDefinition> cards, string context)
    {
        try
        {
            return Modeling.Parse.Layout.CardLayoutRefResolver.resolve(token, cards, context);
        }
        catch (ArchSpec.Modeling.Core.ArchSpecParseException ex)
        {
            throw new ArchSpecParseException(ex.Message, ex.SourceOffset);
        }
    }
}
