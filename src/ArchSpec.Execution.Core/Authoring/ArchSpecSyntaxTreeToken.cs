using ArchSpecSyntaxKind = ArchSpec.Modeling.Parse.Syntax.ArchSpecSyntaxKind;
namespace ArchSpec.Execution.Authoring;

/// <summary>Leaf token attached to a syntax tree node.</summary>
public readonly record struct ArchSpecSyntaxTreeToken(
    int Start,
    int Length,
    string Text,
    ArchSpecSyntaxKind Kind);
