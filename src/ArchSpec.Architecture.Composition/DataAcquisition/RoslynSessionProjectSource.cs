using System.Xml.Linq;
using ArchSpec.Architecture;
using ArchSpec.Architecture.Engines.Roslyn;
using AIGuiders.Platform.Execution.Ide.Session;
using AIGuiders.Platform.Modeling.Core.Identity;
using AIGuiders.Platform.Modeling.Ide.Session;
using AIGuiders.Platform.Modeling.Language;
using DotNetWorkspace.Core;
using Microsoft.FSharp.Collections;
using GdlDotNet = AIGuiders.Platform.Modeling.Ide.Session.DotNetLanguage;

namespace ArchSpec.Architecture.DataAcquisition;

public sealed class RoslynSessionProjectSource : IRoslynProjectSource
{
    private const string DefaultImplicitUsingsText = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    public IReadOnlyList<RoslynSourceProject> ResolveProjects(ArchitectureEngineOptions options) =>
        options.ProjectPaths is { Count: > 0 }
            ? LoadProjects(options.ProjectPaths, options.Configuration)
            : LoadFromSolutionOrRoot(options.SolutionPath, options.RepoRoot, options.Configuration);

    public IReadOnlyList<ObservedProjectInfo> ResolveProjectInfos(ArchitectureEngineOptions options)
    {
        if (options.ProjectPaths is { Count: > 0 })
        {
            var list = new List<ObservedProjectInfo>(options.ProjectPaths.Count);
            foreach (var path in options.ProjectPaths)
            {
                if (!File.Exists(path))
                    continue;
                var full = Path.GetFullPath(path);
                var meta = ReadProjectMetadata(full);
                var lang = full.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase)
                    ? LanguageIds.Fsharp
                    : LanguageIds.Csharp;
                var rel = !string.IsNullOrWhiteSpace(options.RepoRoot)
                    ? Path.GetRelativePath(Path.GetFullPath(options.RepoRoot), full).Replace('\\', '/')
                    : full;
                list.Add(new ObservedProjectInfo(meta.AssemblyName, lang, rel));
            }
            return list;
        }

        var anchor = !string.IsNullOrWhiteSpace(options.SolutionPath)
            ? Path.GetFullPath(options.SolutionPath)
            : !string.IsNullOrWhiteSpace(options.RepoRoot)
                ? ResolveSolutionAnchor(Path.GetFullPath(options.RepoRoot))
                : null;

        if (anchor is null || !File.Exists(anchor))
            return [];

        IReadOnlyList<string>? allowedPrefixes = null;
        if (string.IsNullOrWhiteSpace(options.SolutionPath) && !string.IsNullOrWhiteSpace(options.RepoRoot))
        {
            var fullRoot = Path.GetFullPath(options.RepoRoot);
            var prefixes = new[] { "src", "plugins", "connectors", "publishing" }
                .Select(d => Path.Combine(fullRoot, d))
                .Where(Directory.Exists)
                .Select(d => d + Path.DirectorySeparatorChar)
                .ToArray();
            if (prefixes.Length > 0)
                allowedPrefixes = prefixes;
        }

        var runtime = DotNetSlnxGraphSources.LoadRuntime(anchor, MapModule.Empty<string, string>());
        var rootForRel = !string.IsNullOrWhiteSpace(options.RepoRoot)
            ? Path.GetFullPath(options.RepoRoot)
            : Path.GetDirectoryName(anchor);

        var infos = new List<ObservedProjectInfo>();
        foreach (var node in runtime.Session.Graph.Projects)
        {
            if (node.Kind is not ProjectKind.DotNet dn)
                continue;

            var full = Path.GetFullPath(node.AbsolutePath);
            if (allowedPrefixes is not null
                && !allowedPrefixes.Any(prefix => full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var lang = dn.Item.Language.Equals(GdlDotNet.FSharp)
                ? LanguageIds.Fsharp
                : dn.Item.Language.Equals(GdlDotNet.CSharp)
                    ? LanguageIds.Csharp
                    : null;
            if (lang is null)
                continue;

            var meta = ReadProjectMetadata(full);
            var rel = !string.IsNullOrWhiteSpace(rootForRel)
                ? Path.GetRelativePath(rootForRel, full).Replace('\\', '/')
                : full;
            infos.Add(new ObservedProjectInfo(meta.AssemblyName, lang, rel));
        }

        return infos;
    }

    public IReadOnlyList<string> GetTrustedPlatformAssemblyPaths()
    {
        var tpa = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        if (string.IsNullOrWhiteSpace(tpa))
            return [typeof(object).Assembly.Location];

        var coreDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
        var paths = new List<string>();
        foreach (var path in tpa.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var fileName = Path.GetFileName(path);
            var simpleName = Path.GetFileNameWithoutExtension(path);

            var isRuntimeDir = coreDir is not null
                && string.Equals(Path.GetDirectoryName(path), coreDir, StringComparison.OrdinalIgnoreCase);
            var isStdName = fileName.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
                || string.Equals(simpleName, "mscorlib", StringComparison.OrdinalIgnoreCase)
                || string.Equals(simpleName, "netstandard", StringComparison.OrdinalIgnoreCase)
                || string.Equals(simpleName, "Microsoft.CSharp", StringComparison.OrdinalIgnoreCase);

            if (isRuntimeDir && isStdName && File.Exists(path))
                paths.Add(path);
        }

        return paths;
    }

    public static string? ResolveSolutionAnchor(string repoRoot)
    {
        if (!Directory.Exists(repoRoot))
            return null;

        var slnx = Directory.EnumerateFiles(repoRoot, "*.slnx", SearchOption.TopDirectoryOnly)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        if (slnx is not null)
            return slnx;

        return Directory.EnumerateFiles(repoRoot, "*.sln", SearchOption.TopDirectoryOnly)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    public static IReadOnlyList<RoslynSourceProject> LoadFromSolutionOrRoot(
        string? solutionPath,
        string? repoRoot,
        string? preferredConfig = null)
    {
        var anchor = !string.IsNullOrWhiteSpace(solutionPath)
            ? Path.GetFullPath(solutionPath)
            : !string.IsNullOrWhiteSpace(repoRoot)
                ? ResolveSolutionAnchor(Path.GetFullPath(repoRoot))
                : null;

        if (anchor is null || !File.Exists(anchor))
            return [];

        IReadOnlyList<string>? allowedPrefixes = null;
        if (string.IsNullOrWhiteSpace(solutionPath) && !string.IsNullOrWhiteSpace(repoRoot))
        {
            var fullRoot = Path.GetFullPath(repoRoot);
            var prefixes = new[] { "src", "plugins", "connectors", "publishing" }
                .Select(d => Path.Combine(fullRoot, d))
                .Where(Directory.Exists)
                .Select(d => d + Path.DirectorySeparatorChar)
                .ToArray();
            if (prefixes.Length > 0)
                allowedPrefixes = prefixes;
        }

        var runtime = DotNetSlnxGraphSources.LoadRuntime(anchor, MapModule.Empty<string, string>());
        return FromSessionRuntime(runtime, allowedPrefixes, preferredConfig);
    }

    public static IReadOnlyList<RoslynSourceProject> LoadProjects(
        IReadOnlyList<string> projectPaths,
        string? preferredConfig = null)
    {
        var projects = new List<RoslynSourceProject>(projectPaths.Count);
        foreach (var path in projectPaths)
        {
            if (!File.Exists(path))
                continue;
            var runtime = DotNetSlnxGraphSources.LoadRuntime(Path.GetFullPath(path), MapModule.Empty<string, string>());
            projects.AddRange(FromSessionRuntime(runtime, allowedPrefixes: null, preferredConfig));
        }

        return projects
            .GroupBy(p => p.EffectiveId)
            .Select(g => g.First())
            .ToArray();
    }

    private static IReadOnlyList<RoslynSourceProject> FromSessionRuntime(
        SessionRuntime runtime,
        IReadOnlyList<string>? allowedPrefixes,
        string? preferredConfig)
    {
        var configOrder = string.IsNullOrWhiteSpace(preferredConfig)
            ? new[] { "Debug", "Release" }
            : [preferredConfig, string.Equals(preferredConfig, "Release", StringComparison.OrdinalIgnoreCase) ? "Debug" : "Release"];

        var csharpNodes = runtime.Session.Graph.Projects
            .Where(p => p.Kind is ProjectKind.DotNet dn && dn.Item.Language.Equals(GdlDotNet.CSharp))
            .Where(p =>
            {
                if (allowedPrefixes is null)
                    return true;
                var full = Path.GetFullPath(p.AbsolutePath);
                return allowedPrefixes.Any(prefix => full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            })
            .ToArray();

        var metaByProjectId = runtime.Session.Graph.Projects
            .ToDictionary(p => p.Id, p => ReadProjectMetadata(p.AbsolutePath));

        var (refIdsByProj, refNamesByProj) = BuildProjectRefMaps(runtime.Session.Graph, metaByProjectId);
        var sourcesByOwner = GroupSourcesByOwner(runtime);

        var binSegment = Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar;
        var objSegment = Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar;
        var result = new List<RoslynSourceProject>(csharpNodes.Length);

        foreach (var node in csharpNodes)
        {
            var fullProjPath = Path.GetFullPath(node.AbsolutePath);
            var projectDir = Path.GetDirectoryName(fullProjPath)!;
            var meta = metaByProjectId[node.Id];

            var refIds = refIdsByProj.TryGetValue(node.Id, out var idList) ? (IReadOnlyList<ProjectId>)idList : [];
            var refNames = refNamesByProj.TryGetValue(node.Id, out var nameList) ? (IReadOnlyList<string>)nameList : [];
            var rawDocs = sourcesByOwner.TryGetValue(node.Id, out var docList) ? docList : [];

            var sources = CollectProjectSources(rawDocs, projectDir, binSegment, objSegment);
            var metadataRefs = CollectMetadataReferences(fullProjPath, projectDir, meta.AssemblyName, configOrder, out var matchedConfig);
            AppendImplicitUsings(sources, projectDir, matchedConfig, meta.ImplicitUsings);

            result.Add(new RoslynSourceProject(
                meta.AssemblyName,
                meta.RootNamespace,
                fullProjPath,
                refNames,
                meta.Packages,
                sources,
                metadataRefs,
                Id: node.Id,
                ProjectReferenceIds: refIds));
        }

        return result;
    }

    private static (Dictionary<ProjectId, List<ProjectId>>, Dictionary<ProjectId, List<string>>) BuildProjectRefMaps(
        SolutionGraph graph,
        Dictionary<ProjectId, (string AssemblyName, string RootNamespace, bool ImplicitUsings, IReadOnlyList<string> Packages)> metaByProjectId)
    {
        var refIds = new Dictionary<ProjectId, List<ProjectId>>();
        var refNames = new Dictionary<ProjectId, List<string>>();
        foreach (var rel in SolutionGraphModule.projectRefEdges(graph))
        {
            if (rel.From is not GraphNodeRef.SessionProject fromNode || rel.To is not GraphNodeRef.SessionProject toNode)
                continue;
            if (!metaByProjectId.TryGetValue(toNode.Item, out var targetMeta))
                continue;

            if (!refIds.TryGetValue(fromNode.Item, out var idList))
                refIds[fromNode.Item] = idList = [];
            if (!idList.Contains(toNode.Item))
                idList.Add(toNode.Item);

            if (!refNames.TryGetValue(fromNode.Item, out var nameList))
                refNames[fromNode.Item] = nameList = [];
            if (!nameList.Contains(targetMeta.AssemblyName, StringComparer.OrdinalIgnoreCase))
                nameList.Add(targetMeta.AssemblyName);
        }
        return (refIds, refNames);
    }

    private static Dictionary<ProjectId, List<(string Path, string Text)>> GroupSourcesByOwner(SessionRuntime runtime)
    {
        var map = new Dictionary<ProjectId, List<(string Path, string Text)>>();
        foreach (var kv in runtime.Registry)
        {
            if (!runtime.Contents.TryGetValue(kv.Key, out var content))
                continue;
            if (!map.TryGetValue(kv.Value.Owner, out var list))
                map[kv.Value.Owner] = list = [];
            list.Add((kv.Value.Path.Value, content.text));
        }
        return map;
    }

    private static List<RoslynSourceFile> CollectProjectSources(
        List<(string Path, string Text)> rawDocs,
        string projectDir,
        string binSegment,
        string objSegment)
    {
        var sources = new List<RoslynSourceFile>();
        foreach (var (docPath, text) in rawDocs.OrderBy(d => d.Path, StringComparer.OrdinalIgnoreCase))
        {
            if (!docPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                continue;
            var rel = docPath.AsSpan(Math.Min(projectDir.Length, docPath.Length));
            if (rel.Contains(binSegment, StringComparison.OrdinalIgnoreCase)
                || rel.Contains(objSegment, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            sources.Add(new RoslynSourceFile(docPath, text, IsGenerated: false));
        }
        return sources;
    }

    private static void AppendImplicitUsings(
        List<RoslynSourceFile> sources,
        string projectDir,
        string? matchedConfig,
        bool implicitUsings)
    {
        var added = false;
        if (matchedConfig is not null)
        {
            var objDir = Path.Combine(projectDir, "obj", matchedConfig, "net11.0");
            if (Directory.Exists(objDir))
            {
                foreach (var gFile in Directory.EnumerateFiles(objDir, "*.GlobalUsings.g.cs", SearchOption.TopDirectoryOnly))
                {
                    sources.Add(new RoslynSourceFile(gFile, File.ReadAllText(gFile), IsGenerated: true));
                    added = true;
                }
            }
        }

        if (!added && implicitUsings)
        {
            sources.Add(new RoslynSourceFile(
                Path.Combine(projectDir, "obj", "__ImplicitUsings.g.cs"),
                DefaultImplicitUsingsText,
                IsGenerated: true));
        }
    }

    private static IReadOnlyList<string> CollectMetadataReferences(
        string fullProjPath,
        string projectDir,
        string assemblyName,
        string[] configOrder,
        out string? matchedConfig)
    {
        var bySimpleName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var ctx = global::DotNetWorkspace.Core.DotNetWorkspace.ProjectContext.Load(
                fullProjPath,
                new ProjectContextLoadOptions(
                    EnsureRestore: false,
                    EnsureBuild: false,
                    MinimumPhase: ProjectContextPhase.ProjectFile));

            foreach (var refDll in ctx.ReferenceAssemblies)
            {
                if (!File.Exists(refDll))
                    continue;
                var simple = Path.GetFileNameWithoutExtension(refDll);
                if (!string.Equals(simple, assemblyName, StringComparison.OrdinalIgnoreCase))
                    bySimpleName.TryAdd(simple, refDll);
            }
        }
        catch
        {
            // Fallback below handles unrestored/synthetic trees.
        }

        matchedConfig = null;
        foreach (var cfg in configOrder)
        {
            var binDir = Path.Combine(projectDir, "bin", cfg, "net11.0");
            if (!Directory.Exists(binDir))
                continue;

            matchedConfig = cfg;
            foreach (var dll in Directory.EnumerateFiles(binDir, "*.dll", SearchOption.TopDirectoryOnly))
            {
                var simple = Path.GetFileNameWithoutExtension(dll);
                if (!string.Equals(simple, assemblyName, StringComparison.OrdinalIgnoreCase))
                    bySimpleName.TryAdd(simple, dll);
            }
            break;
        }

        return bySimpleName.Values.ToArray();
    }

    private static (string AssemblyName, string RootNamespace, bool ImplicitUsings, IReadOnlyList<string> Packages) ReadProjectMetadata(string projPath)
    {
        var defaultName = Path.GetFileNameWithoutExtension(projPath);
        if (!File.Exists(projPath))
            return (defaultName, defaultName, true, []);

        var doc = XDocument.Load(projPath);
        var assemblyName = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "AssemblyName")?.Value.Trim();
        if (string.IsNullOrWhiteSpace(assemblyName))
            assemblyName = defaultName;

        var rootNamespace = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "RootNamespace")?.Value.Trim();
        if (string.IsNullOrWhiteSpace(rootNamespace))
            rootNamespace = assemblyName;

        var implicitUsingsRaw = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "ImplicitUsings")?.Value.Trim();
        var implicitUsings = !string.Equals(implicitUsingsRaw, "disable", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(implicitUsingsRaw, "false", StringComparison.OrdinalIgnoreCase);

        var packages = doc.Descendants()
            .Where(e => e.Name.LocalName == "PackageReference")
            .Select(e => e.Attribute("Include")?.Value?.Trim())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return (assemblyName, rootNamespace, implicitUsings, packages);
    }
}
