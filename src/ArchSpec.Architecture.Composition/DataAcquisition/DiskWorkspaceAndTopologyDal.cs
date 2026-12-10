using System.Xml.Linq;
using ArchSpec.Architecture;
using AIGuiders.Platform.Execution.Ide.Session;
using AIGuiders.Platform.Modeling.Ide.Session;
using AIGuiders.Platform.Modeling.Language.Parse.Core;
using Microsoft.FSharp.Core;

namespace ArchSpec.Architecture.DataAcquisition;

public sealed class DiskLanguageWorkspaceSource : ILanguageWorkspaceSource
{
    public bool FileExists(string path) => File.Exists(path);
    public bool DirectoryExists(string path) => Directory.Exists(path);

    public FSharpOption<string> TryReadText(string path) =>
        File.Exists(path) ? FSharpOption<string>.Some(File.ReadAllText(path)) : FSharpOption<string>.None;

    public string[] EnumerateFiles(string directory, string pattern, bool recursive) =>
        Directory.Exists(directory)
            ? Directory.GetFiles(directory, pattern, recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
            : [];
}

public sealed class DotNetSlnxTopologySource : ISolutionTopologySource
{
    public SolutionTopologySnapshot Load(string slnxPath)
    {
        var fullSlnx = Path.GetFullPath(slnxPath);
        var slnxDir = Path.GetDirectoryName(fullSlnx)!;
        var graph = DotNetSlnxGraphSources.Load(fullSlnx);

        var nameById = graph.Projects.ToDictionary(
            p => p.Id,
            p => ReadAssemblyName(p.AbsolutePath));

        var items = graph.Projects
            .Select(p =>
            {
                var abs = Path.GetFullPath(p.AbsolutePath);
                var rel = Path.GetRelativePath(slnxDir, abs).Replace('\\', '/');
                return new ReverseProjectItem(nameById[p.Id], rel);
            })
            .ToArray();

        var edges = new List<ReverseProjectEdge>();
        foreach (var rel in SolutionGraphModule.projectRefEdges(graph))
        {
            if (rel.From is GraphNodeRef.SessionProject fromNode
                && rel.To is GraphNodeRef.SessionProject toNode
                && nameById.TryGetValue(fromNode.Item, out var fromName)
                && nameById.TryGetValue(toNode.Item, out var toName))
            {
                edges.Add(new ReverseProjectEdge(fromName, toName));
            }
        }

        return new SolutionTopologySnapshot(items, edges);
    }

    private static string ReadAssemblyName(string projPath)
    {
        var fallback = Path.GetFileNameWithoutExtension(projPath);
        if (!File.Exists(projPath))
            return fallback;
        try
        {
            var doc = XDocument.Load(projPath);
            var asm = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "AssemblyName")?.Value.Trim();
            return string.IsNullOrWhiteSpace(asm) ? fallback : asm;
        }
        catch
        {
            return fallback;
        }
    }
}
