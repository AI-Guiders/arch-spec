namespace ArchSpec.Execution.Authoring;

/// <summary>Structural node in a ArchSpec syntax tree.</summary>
public sealed class ArchSpecSyntaxNode
{
    public ArchSpecSyntaxNode(
        ArchSpecAstNodeKind kind,
        int start,
        int length,
        IReadOnlyList<ArchSpecSyntaxTreeToken> tokens,
        IReadOnlyList<ArchSpecSyntaxNode> children)
    {
        Kind = kind;
        Start = start;
        Length = length;
        Tokens = tokens;
        Children = children;
    }

    public ArchSpecAstNodeKind Kind { get; }

    public int Start { get; }

    public int Length { get; }

    public int End => Start + Length;

    public IReadOnlyList<ArchSpecSyntaxTreeToken> Tokens { get; }

    public IReadOnlyList<ArchSpecSyntaxNode> Children { get; }

    public bool Contains(int offset) => offset >= Start && offset < End;

    public ArchSpecSyntaxNode? FindNodeAt(int offset)
    {
        if (!Contains(offset))
        {
            return null;
        }

        var deepest = this;
        foreach (var child in Children)
        {
            if (child.FindNodeAt(offset) is { } deeper)
            {
                deepest = deeper;
            }
        }

        return deepest;
    }
}
