using Microsoft.FSharp.Reflection;

namespace ArchSpec.Core.Tests;

internal static class CardClickEffectTestData
{
    private static readonly Type UnionType = typeof(ArchSpec.Modeling.Parse.Card.CardClickEffect);

    public static string CaseName(ArchSpec.Modeling.Parse.Card.CardClickEffect effect) =>
        FSharpValue.GetUnionFields(effect, UnionType, null).Item1.Name;

    public static object?[] Fields(ArchSpec.Modeling.Parse.Card.CardClickEffect effect) =>
        FSharpValue.GetUnionFields(effect, UnionType, null).Item2;
}
