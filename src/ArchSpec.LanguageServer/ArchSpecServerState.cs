using System.Collections.Concurrent;
using ArchSpec.Execution.Compilation;

namespace ArchSpec.LanguageServer;

internal sealed class ArchSpecServerState
{
    private readonly ConcurrentDictionary<string, string> _documents =
        new(StringComparer.OrdinalIgnoreCase);

    private ArchSpecWorkspaceIndex _index = new();

    public ArchSpecWorkspaceIndex Index => _index;

    public void SetWorkspaceRoots(IEnumerable<string> roots)
    {
        var merged = new ArchSpecWorkspaceIndex();
        foreach (var root in roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var scanned = ArchSpecWorkspaceIndex.Scan(root);
            foreach (var unit in scanned.Units)
            {
                merged.RegisterUnit(unit);
            }

            foreach (var (id, path) in scanned.Diagrams)
            {
                merged.RegisterDiagram(id, path);
            }

            foreach (var (id, path) in scanned.Presentations)
            {
                merged.RegisterPresentation(id, path);
            }
        }

        _index = merged;
    }

    public void RescanWorkspaceRoots(IEnumerable<string> roots) => SetWorkspaceRoots(roots);

    public void OpenDocument(string path, string text)
    {
        _documents[path] = text;
        RegisterFromOpenDocument(path, text);
    }

    public void ChangeDocument(string path, string text)
    {
        _documents[path] = text;
        RegisterFromOpenDocument(path, text);
    }

    public void CloseDocument(string path) => _documents.Remove(path, out _);

    public string? GetDocumentText(string path) =>
        _documents.TryGetValue(path, out var text) ? text : null;

    private void RegisterFromOpenDocument(string path, string text)
    {
        if (!Path.GetExtension(path).Equals(".ds", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var (kind, id) = ArchSpec.Modeling.Parse.Document.UnitSource.tryKindAndId(text);
        if (!string.IsNullOrWhiteSpace(kind) && !string.IsNullOrWhiteSpace(id))
        {
            var nsOpt = ArchSpec.Modeling.Parse.Document.UnitSource.namespaceOf(text);
            var ns = Microsoft.FSharp.Core.FSharpOption<string>.get_IsSome(nsOpt) ? nsOpt.Value : "";
            _index.RegisterUnit(new ArchSpecUnitDeclaration(kind, id, path, 1) { Namespace = ns });
        }
    }
}
