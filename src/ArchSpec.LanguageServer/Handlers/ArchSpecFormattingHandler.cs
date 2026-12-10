using ArchSpec.Modeling.Parse.Formatting;
using OmniSharp.Extensions.LanguageServer.Protocol.Client.Capabilities;
using OmniSharp.Extensions.LanguageServer.Protocol.Document;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using LspRange = OmniSharp.Extensions.LanguageServer.Protocol.Models.Range;

namespace ArchSpec.LanguageServer.Handlers;

internal sealed class ArchSpecFormattingHandler(ArchSpecServerState state) : IDocumentFormattingHandler
{
    public DocumentFormattingRegistrationOptions GetRegistrationOptions(
        DocumentFormattingCapability capability,
        ClientCapabilities clientCapabilities) =>
        new()
        {
            DocumentSelector = ArchSpecLspHelpers.DocumentSelector,
        };

    public Task<TextEditContainer?> Handle(
        DocumentFormattingParams request,
        CancellationToken cancellationToken)
    {
        var path = ArchSpecLspHelpers.ToPath(request.TextDocument.Uri);
        var text = state.GetDocumentText(path);
        if (text is null && File.Exists(path))
        {
            text = File.ReadAllText(path);
        }

        if (string.IsNullOrEmpty(text))
        {
            return Task.FromResult<TextEditContainer?>(null);
        }

        var options = new ArchSpecFormatOptions
        {
            IndentStyle = request.Options.InsertSpaces ? "space" : "tab",
            IndentSize = (int)Math.Clamp(request.Options.TabSize, 1, 8),
            EndOfLine = "lf",
            TrimTrailingWhitespace = true,
            InsertFinalNewline = true,
            ArchSpecFormatOnSave = true,
            ArchSpecMaxConsecutiveBlankLines = 1,
            ArchSpecIndentBlockBody = true,
            ArchSpecBlankLineBetweenBlocks = true,
            ArchSpecPreserveBlankLineBeforeEnd = false,
        };

        var formatted = ArchSpecBlockFormatter.format(text, options);
        if (string.Equals(text, formatted, StringComparison.Ordinal))
        {
            return Task.FromResult<TextEditContainer?>(new TextEditContainer());
        }

        var lines = text.Split('\n');
        var edit = new TextEdit
        {
            Range = new LspRange(
                new Position(0, 0),
                new Position(lines.Length, 0)),
            NewText = formatted,
        };

        return Task.FromResult<TextEditContainer?>(new TextEditContainer(edit));
    }
}
