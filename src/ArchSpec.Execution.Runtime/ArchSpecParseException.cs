namespace ArchSpec.Execution.Runtime;

public sealed class ArchSpecParseException : Exception
{
    public ArchSpecParseException(string message, int? sourceOffset = null)
        : base(message)
    {
        SourceOffset = sourceOffset;
    }

    /// <summary>0-based character offset in source text, when known.</summary>
    public int? SourceOffset { get; }
}
