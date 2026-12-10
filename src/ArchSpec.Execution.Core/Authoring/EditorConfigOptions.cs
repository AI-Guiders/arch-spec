namespace ArchSpec.Execution.Authoring.EditorConfig;

/// <summary>Resolved EditorConfig + ArchSpec formatter options for a document file.</summary>
public sealed record EditorConfigOptions
{
    public static EditorConfigOptions Default { get; } = new();

    public string IndentStyle { get; init; } = "space";
    public int IndentSize { get; init; } = 4;
    public int TabWidth { get; init; } = 4;
    public string EndOfLine { get; init; } = "lf";
    public bool TrimTrailingWhitespace { get; init; } = true;
    public bool InsertFinalNewline { get; init; } = true;

    public bool ArchSpecFormatOnSave { get; init; } = true;
    public int ArchSpecMaxConsecutiveBlankLines { get; init; } = 1;
    public bool ArchSpecIndentBlockBody { get; init; } = true;
    public bool ArchSpecPreserveBlankLineBeforeEnd { get; init; } = false;
    public bool ArchSpecBlankLineBetweenBlocks { get; init; } = true;

    public string IndentUnit =>
        IndentStyle.Equals("tab", StringComparison.OrdinalIgnoreCase)
            ? "\t"
            : new string(' ', Math.Max(1, IndentSize));

    public string NewLine => EndOfLine.ToLowerInvariant() switch
    {
        "crlf" => "\r\n",
        "cr" => "\r",
        _ => "\n",
    };

    
}


