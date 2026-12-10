using System.Collections.Concurrent;
using AIGuiders.Platform.Modeling.Core.Identity;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ArchSpec.Architecture.Engines.Roslyn;

internal static class RoslynProjectCompiler
{
    private static readonly ConcurrentDictionary<string, MetadataReference> MetadataCache =
        new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<CompiledProject> CompileProjects(
        IReadOnlyList<RoslynSourceProject> projects,
        IReadOnlyDictionary<string, MetadataReference> bclReferences,
        string? repoRoot,
        Func<RoslynSourceProject, bool> shouldWalk)
    {
        var ordered = TopoSortProjects(projects);
        var builtByName = new Dictionary<string, CSharpCompilation>(StringComparer.OrdinalIgnoreCase);
        var compiled = new List<CompiledProject>(ordered.Count);
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);

        foreach (var proj in ordered)
        {
            var treeEntries = new List<(SyntaxTree Tree, bool IsGenerated)>(proj.Sources.Count);
            foreach (var src in proj.Sources)
            {
                var tree = CSharpSyntaxTree.ParseText(src.Text, parseOptions, path: src.Path);
                treeEntries.Add((tree, src.IsGenerated));
            }

            var refsByName = new Dictionary<string, MetadataReference>(StringComparer.OrdinalIgnoreCase);

            foreach (var (bclName, bclRef) in bclReferences)
                refsByName[bclName] = bclRef;

            foreach (var dllPath in proj.MetadataReferencePaths)
            {
                if (string.IsNullOrWhiteSpace(dllPath))
                    continue;
                var simpleName = Path.GetFileNameWithoutExtension(dllPath);
                if (string.Equals(simpleName, proj.AssemblyName, StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    refsByName[simpleName] = MetadataCache.GetOrAdd(
                        Path.GetFullPath(dllPath),
                        static p => MetadataReference.CreateFromFile(p));
                }
                catch
                {
                    // Skip unresolvable synthetic paths.
                }
            }

            foreach (var refProjName in proj.ProjectReferences)
            {
                if (!refsByName.ContainsKey(refProjName) && builtByName.TryGetValue(refProjName, out var depComp))
                    refsByName[refProjName] = depComp.ToMetadataReference();
            }

            var compilation = CSharpCompilation.Create(
                assemblyName: proj.AssemblyName,
                syntaxTrees: treeEntries.Select(t => t.Tree),
                references: refsByName.Values,
                options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            builtByName[proj.AssemblyName] = compilation;

            var declaredTypes = new List<INamedTypeSymbol>();
            RoslynSymbolHelpers.CollectDeclaredTypes(compilation.Assembly.GlobalNamespace, declaredTypes);

            var deps = new List<SymbolDependency>();
            if (shouldWalk(proj))
            {
                var seen = new HashSet<(string RelPath, string Member, string Needle, string? Asm, string? FullName, bool IsUsing)>(
                    SymbolDepKeyComparer.OrdinalIgnoreCase);

                foreach (var (tree, isGenerated) in treeEntries)
                {
                    if (isGenerated)
                        continue;

                    var model = compilation.GetSemanticModel(tree);
                    var rawPath = string.IsNullOrEmpty(tree.FilePath) ? proj.AssemblyName : tree.FilePath;
                    var relPath = RoslynSymbolHelpers.NormalizeAnchorFilePath(rawPath, repoRoot);

                    var walker = new DependencySyntaxWalker(model, relPath, deps, seen);
                    walker.Visit(tree.GetRoot());
                }
            }

            compiled.Add(new CompiledProject(proj, compilation, declaredTypes, deps));
        }

        return compiled;
    }

    public static IReadOnlyDictionary<string, MetadataReference> BuildBclReferences(IReadOnlyList<string> assemblyPaths)
    {
        var map = new Dictionary<string, MetadataReference>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in assemblyPaths)
        {
            if (string.IsNullOrWhiteSpace(path))
                continue;
            var simpleName = Path.GetFileNameWithoutExtension(path);
            try
            {
                map.TryAdd(simpleName, MetadataCache.GetOrAdd(path, static p => MetadataReference.CreateFromFile(p)));
            }
            catch
            {
                // Ignore unresolvable path.
            }
        }
        return map;
    }

    private static List<RoslynSourceProject> TopoSortProjects(IReadOnlyList<RoslynSourceProject> projects)
    {
        var byId = projects.ToDictionary(p => p.EffectiveId);
        var byName = projects.ToDictionary(p => p.AssemblyName, StringComparer.OrdinalIgnoreCase);
        var state = new Dictionary<ProjectId, int>();
        var ordered = new List<RoslynSourceProject>(projects.Count);

        void Visit(RoslynSourceProject proj)
        {
            var pid = proj.EffectiveId;
            if (state.TryGetValue(pid, out var s) && s != 0)
                return;

            state[pid] = 1;
            if (proj.ProjectReferenceIds is { Count: > 0 })
            {
                foreach (var depId in proj.ProjectReferenceIds)
                {
                    if (byId.TryGetValue(depId, out var depProj) && !state.ContainsKey(depProj.EffectiveId))
                        Visit(depProj);
                }
            }
            else
            {
                foreach (var depName in proj.ProjectReferences)
                {
                    if (byName.TryGetValue(depName, out var depProj) && !state.ContainsKey(depProj.EffectiveId))
                        Visit(depProj);
                }
            }

            state[pid] = 2;
            ordered.Add(proj);
        }

        foreach (var p in projects)
        {
            if (!state.ContainsKey(p.EffectiveId))
                Visit(p);
        }

        return ordered;
    }
}
