using ArchSpecSyntaxKind = ArchSpec.Modeling.Parse.Syntax.ArchSpecSyntaxKind;
namespace ArchSpec.Execution.Authoring;

/// <summary>Classified syntax span from <see cref="ArchSpecSyntaxPipeline"/>.</summary>
public readonly record struct ArchSpecSyntaxSpan(int Start, int Length, ArchSpecSyntaxKind Kind);
