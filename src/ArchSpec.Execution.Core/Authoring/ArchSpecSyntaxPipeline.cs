using ArchSpecSyntaxKind = ArchSpec.Modeling.Parse.Syntax.ArchSpecSyntaxKind;
using FsharpSyntax = ArchSpec.Modeling.Parse.Syntax;

namespace ArchSpec.Execution.Authoring;

public static class ArchSpecSyntaxPipeline
{
    public static IReadOnlyList<ArchSpecSyntaxSpan> Classify(string text) =>
        FsharpSyntax.ArchSpecSyntaxClassifier.classify(text)
            .Select(span => new ArchSpecSyntaxSpan(span.Start, span.Length, (ArchSpecSyntaxKind)span.Kind))
            .ToArray();

    public static ArchSpecSyntaxTree Parse(string text) =>
        MapTree(FsharpSyntax.SyntaxTree.parse(text));

    private static ArchSpecSyntaxTree MapTree(FsharpSyntax.ParseTree tree) =>
        new(tree.Text, MapNode(tree.Root));

    private static ArchSpecSyntaxNode MapNode(FsharpSyntax.ArchSpecAstNode node)
    {
        var span = FsharpSyntax.ArchSpecAst.span(node);
        return new(
            (ArchSpecAstNodeKind)FsharpSyntax.ArchSpecAst.nodeKind(node),
            span.Start,
            span.Length,
            FsharpSyntax.ArchSpecAst.tokens(node)
                .Select(token => new ArchSpecSyntaxTreeToken(
                    token.Span.Start,
                    token.Span.Length,
                    token.Text,
                    (ArchSpecSyntaxKind)token.Kind))
                .ToArray(),
            FsharpSyntax.ArchSpecAst.members(node).Select(MapNode).ToArray());
    }
}
