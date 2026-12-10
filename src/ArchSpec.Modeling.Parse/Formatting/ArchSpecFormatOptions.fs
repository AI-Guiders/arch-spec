namespace ArchSpec.Modeling.Parse.Formatting

/// <summary>EditorConfig + ArchSpec formatter options (ARCHSPEC-ADR-0053).</summary>
[<CLIMutable>]
type ArchSpecFormatOptions =
    { IndentStyle: string
      IndentSize: int
      EndOfLine: string
      TrimTrailingWhitespace: bool
      InsertFinalNewline: bool
      ArchSpecFormatOnSave: bool
      ArchSpecMaxConsecutiveBlankLines: int
      ArchSpecIndentBlockBody: bool
      ArchSpecPreserveBlankLineBeforeEnd: bool
      ArchSpecBlankLineBetweenBlocks: bool }

module ArchSpecFormatOptions =
    let defaultOptions =
        { IndentStyle = "space"
          IndentSize = 4
          EndOfLine = "lf"
          TrimTrailingWhitespace = true
          InsertFinalNewline = true
          ArchSpecFormatOnSave = true
          ArchSpecMaxConsecutiveBlankLines = 1
          ArchSpecIndentBlockBody = true
          ArchSpecPreserveBlankLineBeforeEnd = false
          ArchSpecBlankLineBetweenBlocks = true }

    let indentUnit (options: ArchSpecFormatOptions) =
        if options.IndentStyle.Equals("tab", System.StringComparison.OrdinalIgnoreCase) then "\t"
        else System.String(' ', max 1 options.IndentSize)

    let newLine (options: ArchSpecFormatOptions) =
        match options.EndOfLine.ToLowerInvariant() with
        | "crlf" -> "\r\n"
        | "cr" -> "\r"
        | _ -> "\n"
