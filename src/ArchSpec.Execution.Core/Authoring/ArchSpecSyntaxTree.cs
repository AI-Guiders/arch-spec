namespace ArchSpec.Execution.Authoring;

/// <summary>Parse tree for ArchSpec source text (IDE foundation).</summary>
public sealed class ArchSpecSyntaxTree
{
    public ArchSpecSyntaxTree(string text, ArchSpecSyntaxNode root)
    {
        Text = text;
        Root = root;
    }

    public string Text { get; }

    public ArchSpecSyntaxNode Root { get; }

    public ArchSpecSyntaxNode? FindNodeAt(int offset) => Root.FindNodeAt(offset);

    public IReadOnlyList<ArchSpecSyntaxSpan> ClassifiedSpans() =>
        ArchSpecSyntaxPipeline.Classify(Text);
}
