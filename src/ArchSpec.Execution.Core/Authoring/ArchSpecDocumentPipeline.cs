using ArchSpec.Modeling.Parse.Formatting;

namespace ArchSpec.Execution.Authoring;

public static class ArchSpecDocumentPipeline
{
    static readonly HashSet<string> ArchSpecDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        // Units and shells (ADR-0101/0102). `.sql` and `.toml` are repo assets that still get newline hygiene.
        ".as", ".sql", ".toml",
    };

    public static EditorConfig.EditorConfigOptions ResolveOptions(string absoluteFilePath, string? searchRoot = null) =>
        EditorConfig.EditorConfigResolver.ResolveForFile(absoluteFilePath, searchRoot);

    public static bool SupportsDocumentPipeline(string absoluteFilePath) =>
        ArchSpecDocumentExtensions.Contains(Path.GetExtension(absoluteFilePath));

    public static string Format(string text, string absoluteFilePath, string? searchRoot = null)
    {
        var options = ResolveOptions(absoluteFilePath, searchRoot);
        var normalized = Formatting.ArchSpecTextHygiene.NormalizeNewlines(text);
        var formatted = IsArchSpecSurface(absoluteFilePath)
            ? FormatArchSpec(normalized, options)
            : normalized;
        return Formatting.ArchSpecTextHygiene.Apply(formatted, options);
    }

    public static string PrepareForSave(string text, string absoluteFilePath, string? searchRoot = null)
    {
        if (!SupportsDocumentPipeline(absoluteFilePath))
        {
            return text;
        }

        var options = ResolveOptions(absoluteFilePath, searchRoot);
        var working = options.ArchSpecFormatOnSave
            ? Format(text, absoluteFilePath, searchRoot)
            : Formatting.ArchSpecTextHygiene.Apply(text, options);
        return working;
    }

    static string FormatArchSpec(string text, EditorConfig.EditorConfigOptions options) =>
        ArchSpecBlockFormatter.format(
            text,
            new ArchSpecFormatOptions
            {
                IndentStyle = options.IndentStyle,
                IndentSize = options.IndentSize,
                EndOfLine = options.EndOfLine,
                TrimTrailingWhitespace = options.TrimTrailingWhitespace,
                InsertFinalNewline = options.InsertFinalNewline,
                ArchSpecFormatOnSave = options.ArchSpecFormatOnSave,
                ArchSpecMaxConsecutiveBlankLines = options.ArchSpecMaxConsecutiveBlankLines,
                ArchSpecIndentBlockBody = options.ArchSpecIndentBlockBody,
                ArchSpecPreserveBlankLineBeforeEnd = options.ArchSpecPreserveBlankLineBeforeEnd,
                ArchSpecBlankLineBetweenBlocks = options.ArchSpecBlankLineBetweenBlocks,
            });

    static bool IsArchSpecSurface(string absoluteFilePath)
    {
        var ext = Path.GetExtension(absoluteFilePath);
        return ext.Equals(".as", StringComparison.OrdinalIgnoreCase) ||
               ext.StartsWith(".dash", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".catalog.gdl", StringComparison.OrdinalIgnoreCase);
    }
}
