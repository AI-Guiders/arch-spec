using ArchSpec.Modeling.Parse.Lexing;

namespace ArchSpec.Execution.Parsing;

internal static class ParserUtilities
{
    public static TokenReader CreateReader(string text) =>
        new(Modeling.Parse.Lexing.ArchSpecLexer.tokenize(text), sourceText: text);

    /// <summary>Reads optional <c>ref &lt;id&gt;</c> postfix without crossing a newline.</summary>
    public static string? TryReadLayoutRef(TokenReader reader)
    {
        if (!reader.TryKeywordSameLine("ref"))
        {
            return null;
        }

        return reader.ReadIdentSameLine();
    }
}
