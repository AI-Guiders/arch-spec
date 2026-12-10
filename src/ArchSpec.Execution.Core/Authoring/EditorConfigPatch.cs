namespace ArchSpec.Execution.Authoring.EditorConfig;

internal sealed class EditorConfigPatch
{
    public bool HasIndentStyle { get; private set; }
    public string IndentStyle { get; private set; } = "space";
    public bool HasIndentSize { get; private set; }
    public int IndentSize { get; private set; }
    public bool HasTabWidth { get; private set; }
    public int TabWidth { get; private set; }
    public bool HasEndOfLine { get; private set; }
    public string EndOfLine { get; private set; } = "lf";
    public bool HasTrimTrailingWhitespace { get; private set; }
    public bool TrimTrailingWhitespace { get; private set; }
    public bool HasInsertFinalNewline { get; private set; }
    public bool InsertFinalNewline { get; private set; }
    public bool HasArchSpecFormatOnSave { get; private set; }
    public bool ArchSpecFormatOnSave { get; private set; }
    public bool HasArchSpecMaxConsecutiveBlankLines { get; private set; }
    public int ArchSpecMaxConsecutiveBlankLines { get; private set; }
    public bool HasArchSpecIndentBlockBody { get; private set; }
    public bool ArchSpecIndentBlockBody { get; private set; }
    public bool HasArchSpecPreserveBlankLineBeforeEnd { get; private set; }
    public bool ArchSpecPreserveBlankLineBeforeEnd { get; private set; }
    public bool HasArchSpecBlankLineBetweenBlocks { get; private set; }
    public bool ArchSpecBlankLineBetweenBlocks { get; private set; }

    public void Set(string key, string value)
    {
        switch (key.ToLowerInvariant())
        {
            case "indent_style":
                HasIndentStyle = true;
                IndentStyle = value;
                break;
            case "indent_size" when int.TryParse(value, out var indentSize):
                HasIndentSize = true;
                IndentSize = indentSize;
                break;
            case "tab_width" when int.TryParse(value, out var tabWidth):
                HasTabWidth = true;
                TabWidth = tabWidth;
                break;
            case "end_of_line":
                HasEndOfLine = true;
                EndOfLine = value;
                break;
            case "trim_trailing_whitespace":
                HasTrimTrailingWhitespace = true;
                TrimTrailingWhitespace = ParseBool(value);
                break;
            case "insert_final_newline":
                HasInsertFinalNewline = true;
                InsertFinalNewline = ParseBool(value);
                break;
            case "archspec_format_on_save":
                HasArchSpecFormatOnSave = true;
                ArchSpecFormatOnSave = ParseBool(value);
                break;
            case "archspec_max_consecutive_blank_lines" when int.TryParse(value, out var maxBlank):
                HasArchSpecMaxConsecutiveBlankLines = true;
                ArchSpecMaxConsecutiveBlankLines = Math.Max(0, maxBlank);
                break;
            case "archspec_indent_block_body":
                HasArchSpecIndentBlockBody = true;
                ArchSpecIndentBlockBody = ParseBool(value);
                break;
            case "archspec_preserve_blank_line_before_end":
                HasArchSpecPreserveBlankLineBeforeEnd = true;
                ArchSpecPreserveBlankLineBeforeEnd = ParseBool(value);
                break;
            case "archspec_blank_line_between_blocks":
                HasArchSpecBlankLineBetweenBlocks = true;
                ArchSpecBlankLineBetweenBlocks = ParseBool(value);
                break;
        }
    }

    static bool ParseBool(string value) =>
        bool.TryParse(value, out var parsed) && parsed;
}
