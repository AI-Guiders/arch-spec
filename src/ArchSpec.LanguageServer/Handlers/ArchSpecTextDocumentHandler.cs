using ArchSpec.LanguageServer;
using ArchSpec.Execution.Compilation;
using MediatR;
using OmniSharp.Extensions.LanguageServer.Protocol;
using OmniSharp.Extensions.LanguageServer.Protocol.Client.Capabilities;
using OmniSharp.Extensions.LanguageServer.Protocol.Document;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using OmniSharp.Extensions.LanguageServer.Protocol.Server;
using OmniSharp.Extensions.LanguageServer.Protocol.Server.Capabilities;

using ArchSpec.Execution.Runtime;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.LanguageServer.Handlers;

internal sealed class ArchSpecTextDocumentHandler : TextDocumentSyncHandlerBase
{
    private readonly ILanguageServerFacade _facade;
    private readonly ArchSpecServerState _state;

    public ArchSpecTextDocumentHandler(ILanguageServerFacade facade, ArchSpecServerState state)
    {
        _facade = facade;
        _state = state;
    }

    public TextDocumentSyncKind Change { get; } = TextDocumentSyncKind.Full;

    public override TextDocumentAttributes GetTextDocumentAttributes(DocumentUri uri) =>
        new(uri, "archspec");

    protected override TextDocumentSyncRegistrationOptions CreateRegistrationOptions(
        TextSynchronizationCapability capability,
        ClientCapabilities clientCapabilities) =>
        new()
        {
            DocumentSelector = ArchSpecLspHelpers.DocumentSelector,
            Change = Change,
            Save = new SaveOptions { IncludeText = true },
        };

    public override async Task<Unit> Handle(
        DidOpenTextDocumentParams request,
        CancellationToken cancellationToken)
    {
        var path = ArchSpecLspHelpers.ToPath(request.TextDocument.Uri);
        _state.OpenDocument(path, request.TextDocument.Text);
        await PublishDiagnosticsAsync(request.TextDocument.Uri, path, request.TextDocument.Text);
        return Unit.Value;
    }

    public override async Task<Unit> Handle(
        DidChangeTextDocumentParams request,
        CancellationToken cancellationToken)
    {
        var path = ArchSpecLspHelpers.ToPath(request.TextDocument.Uri);
        var text = request.ContentChanges.LastOrDefault()?.Text ?? string.Empty;
        _state.ChangeDocument(path, text);
        await PublishDiagnosticsAsync(request.TextDocument.Uri, path, text);
        return Unit.Value;
    }

    public override async Task<Unit> Handle(
        DidSaveTextDocumentParams request,
        CancellationToken cancellationToken)
    {
        var path = ArchSpecLspHelpers.ToPath(request.TextDocument.Uri);
        var text = request.Text ?? _state.GetDocumentText(path) ?? await ReadFileAsync(path);
        if (text is not null)
        {
            _state.ChangeDocument(path, text);
            await PublishDiagnosticsAsync(request.TextDocument.Uri, path, text);
        }

        return Unit.Value;
    }

    public override Task<Unit> Handle(
        DidCloseTextDocumentParams request,
        CancellationToken cancellationToken)
    {
        _state.CloseDocument(ArchSpecLspHelpers.ToPath(request.TextDocument.Uri));
        return Unit.Task;
    }

    private Task PublishDiagnosticsAsync(DocumentUri uri, string path, string text)
    {
        var specDirectory = ArchSpecLspHelpers.GetSpecDirectory(path);
        var diagnostics = ArchSpecDiagnosticService.ValidateText(
            text,
            path,
            specDirectory,
            ArchSpecParseOptions.Editor);

        _facade.TextDocument.PublishDiagnostics(
            new PublishDiagnosticsParams
            {
                Uri = uri,
                Diagnostics = diagnostics.Select(ArchSpecLspHelpers.ToLspDiagnostic).ToList(),
            });

        return Task.CompletedTask;
    }

    private static async Task<string?> ReadFileAsync(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        return await File.ReadAllTextAsync(path);
    }
}
