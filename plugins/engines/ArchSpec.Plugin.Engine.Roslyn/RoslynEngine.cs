using System.Numerics;
using AIGuiders.Platform.Modeling.Language;
using AIGuiders.Platform.Modeling.LanguageIntelligence.Relations;
using AIGuiders.Platform.Modeling.Paths;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchSpec.Architecture.Engines.Roslyn;

public sealed class RoslynEngine(IRoslynProjectSource projectSource) : IArchitectureEngine
{
    private readonly IRoslynProjectSource _projectSource =
        projectSource ?? throw new ArgumentNullException(nameof(projectSource));

    private readonly Lazy<IReadOnlyDictionary<string, MetadataReference>> _bclReferences =
        new(() => RoslynProjectCompiler.BuildBclReferences(projectSource.GetTrustedPlatformAssemblyPaths()));

    public string Name => "roslyn";
    public bool RequiresCompiledAssemblies => false;

    public ObservedArchitecture Observe(IReadOnlyList<LayerDef> layers, ArchitectureEngineOptions options) =>
        Observe(layers, options, inlineProjects: null);

    public ObservedArchitecture Observe(
        IReadOnlyList<LayerDef> layers,
        ArchitectureEngineOptions options,
        IReadOnlyList<RoslynSourceProject>? inlineProjects)
    {
        var projects = inlineProjects is { Count: > 0 }
            ? inlineProjects
            : _projectSource.ResolveProjects(options);

        if (projects.Count == 0)
        {
            return new ObservedArchitecture(
                Name,
                0,
                0,
                new Dictionary<LayerId, ObservedLayerStats>(),
                [],
                new ObservedDependencyGraph(
                    new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase),
                    new Dictionary<string, IReadOnlySet<LayerId>>(StringComparer.OrdinalIgnoreCase)),
                [new ViolationWitness("discover", "No C# projects found for Roslyn analysis (pass --root or --solution).", FallbackLocation: "discover")]);
        }

        if (layers.Count > 64)
            throw new NotSupportedException($"RoslynEngine supports up to 64 layers (got {layers.Count}).");

        var effectiveRoot = EffectiveRoot(options);

        ulong internalMask = 0;
        ulong assemblyLayerMask = 0;
        ulong refLayerMask = 0;
        var hasNamespaceLayer = false;

        for (var i = 0; i < layers.Count; i++)
        {
            var bit = 1UL << i;
            if (layers[i].Kind is LayerKind.Assembly or LayerKind.Namespace)
                internalMask |= bit;
            if (layers[i].Kind == LayerKind.Assembly)
                assemblyLayerMask |= bit;
            if (layers[i].Kind is LayerKind.Assembly or LayerKind.External)
                refLayerMask |= bit;
            if (layers[i].Kind == LayerKind.Namespace)
                hasNamespaceLayer = true;
        }

        var compiled = RoslynProjectCompiler.CompileProjects(
            projects,
            _bclReferences.Value,
            effectiveRoot,
            shouldWalk: proj =>
            {
                if (hasNamespaceLayer)
                    return true;
                foreach (var idx in EnumerateBits(internalMask))
                {
                    if (MatchesAssemblyPatterns(proj.AssemblyName, layers[idx]))
                        return true;
                }
                return false;
            });

        var totalTypes = compiled.Sum(c => c.DeclaredTypes.Count);
        var projectInfos = inlineProjects is { Count: > 0 }
            ? inlineProjects.Select(p => new ObservedProjectInfo(p.AssemblyName, LanguageIds.Csharp, p.ProjectPath)).ToArray()
            : _projectSource.ResolveProjectInfos(options);

        return BuildObservedArchitecture(
            Name,
            layers,
            internalMask,
            assemblyLayerMask,
            refLayerMask,
            compiled,
            projectInfos,
            totalTypes,
            effectiveRoot,
            options);
    }

    private static ObservedArchitecture BuildObservedArchitecture(
        string engineName,
        IReadOnlyList<LayerDef> layers,
        ulong internalMask,
        ulong assemblyLayerMask,
        ulong refLayerMask,
        IReadOnlyList<CompiledProject> compiled,
        IReadOnlyList<ObservedProjectInfo> projectInfos,
        int totalTypes,
        string? repoRoot,
        ArchitectureEngineOptions options)
    {
        var n = layers.Count;
        var targetLayerCache = new Dictionary<(string? Asm, string? Ns, string? Full, bool IsUsing), ulong>(TargetKeyComparer.OrdinalIgnoreCase);

        ulong MatchTargetMaskCached(string? asm, string? ns, string? full, bool isUsing)
        {
            var key = (asm, ns, full, isUsing);
            if (targetLayerCache.TryGetValue(key, out var cached))
                return cached;

            ulong mask = 0;
            for (var i = 0; i < n; i++)
            {
                if (MatchesTarget(asm, ns, full, isUsing, layers[i]))
                    mask |= 1UL << i;
            }

            targetLayerCache[key] = mask;
            return mask;
        }

        var layerProjectCounts = new int[n];
        var layerTypeCounts = new int[n];
        var edgeProjects = new HashSet<string>?[n, n];
        var edgeWitnesses = new List<ViolationWitness>?[n, n];
        var edgeWitnessSeen = new HashSet<(string Project, string Anchor, string Target)>?[n, n];
        var projWitnessCount = new Dictionary<(int From, int To), int>();

        var edgesByProject = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var layersByProject = new Dictionary<string, IReadOnlySet<LayerId>>(StringComparer.OrdinalIgnoreCase);

        foreach (var proj in compiled)
        {
            var projName = proj.Project.AssemblyName;
            ulong fromMask = 0;
            var layerSet = new HashSet<LayerId>();

            foreach (var fi in EnumerateBits(internalMask))
            {
                if (MatchesProject(proj, layers[fi]))
                {
                    fromMask |= 1UL << fi;
                    layerSet.Add(layers[fi].Id);
                    layerProjectCounts[fi]++;
                    layerTypeCounts[fi] += proj.DeclaredTypes.Count;
                }
            }

            layersByProject[projName] = layerSet;
            var depAdj = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            edgesByProject[projName] = depAdj;

            foreach (var pr in proj.Project.ProjectReferences)
            {
                if (!string.Equals(projName, pr, StringComparison.OrdinalIgnoreCase))
                    depAdj.Add(pr);
            }
            foreach (var dep in proj.Dependencies)
            {
                if (!string.IsNullOrWhiteSpace(dep.TargetAssembly)
                    && !string.Equals(projName, dep.TargetAssembly, StringComparison.OrdinalIgnoreCase))
                {
                    depAdj.Add(dep.TargetAssembly);
                }
            }

            if (fromMask == 0)
                continue;

            projWitnessCount.Clear();
            ulong diffAsmMask = 0;
            ulong sameAsmMask = 0;

            foreach (var pr in proj.Project.ProjectReferences)
            {
                var toMask = MatchTargetMaskCached(pr, null, null, false) & refLayerMask;
                if (toMask == 0)
                    continue;

                diffAsmMask |= toMask;
                var witness = RoslynSymbolHelpers.BuildProjectXmlWitness(proj.Project.ProjectPath, projName, repoRoot, "ProjectReference", pr);
                RecordWitnesses(
                    fromMask,
                    toMask,
                    isSameAsm: false,
                    assemblyLayerMask,
                    witness,
                    options.MaxWitnessesPerProject,
                    options.MaxWitnessesPerEdge,
                    edgeWitnesses,
                    edgeWitnessSeen,
                    projWitnessCount);
            }

            foreach (var pkg in proj.Project.PackageReferences)
            {
                var toMask = MatchTargetMaskCached(pkg, pkg, pkg, false) & refLayerMask;
                if (toMask == 0)
                    continue;

                diffAsmMask |= toMask;
                var witness = RoslynSymbolHelpers.BuildProjectXmlWitness(proj.Project.ProjectPath, projName, repoRoot, "PackageReference", pkg);
                RecordWitnesses(
                    fromMask,
                    toMask,
                    isSameAsm: false,
                    assemblyLayerMask,
                    witness,
                    options.MaxWitnessesPerProject,
                    options.MaxWitnessesPerEdge,
                    edgeWitnesses,
                    edgeWitnessSeen,
                    projWitnessCount);
            }

            foreach (var dep in proj.Dependencies)
            {
                var toMask = MatchTargetMaskCached(dep.TargetAssembly, dep.TargetNamespace, dep.TargetFullName, dep.IsUsingDirective);
                if (toMask == 0)
                    continue;

                var isSameAsm = string.Equals(dep.TargetAssembly, projName, StringComparison.OrdinalIgnoreCase);
                if (isSameAsm)
                    sameAsmMask |= toMask & ~assemblyLayerMask;
                else
                    diffAsmMask |= toMask;

                var witness = new ViolationWitness(projName, dep.Detail, CodeEditAnchor: dep.CodeEditSpec);
                RecordWitnesses(
                    fromMask,
                    toMask,
                    isSameAsm,
                    assemblyLayerMask,
                    witness,
                    options.MaxWitnessesPerProject,
                    options.MaxWitnessesPerEdge,
                    edgeWitnesses,
                    edgeWitnessSeen,
                    projWitnessCount);
            }

            foreach (var fi in EnumerateBits(fromMask))
            {
                var combinedTo = (diffAsmMask | sameAsmMask) & ~(1UL << fi);
                foreach (var ti in EnumerateBits(combinedTo))
                {
                    if ((assemblyLayerMask & (1UL << fi)) != 0
                        && (assemblyLayerMask & (1UL << ti)) != 0
                        && (diffAsmMask & (1UL << ti)) == 0)
                    {
                        continue;
                    }

                    (edgeProjects[fi, ti] ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)).Add(projName);
                }
            }
        }

        var projectsByName = new Dictionary<string, ObservedProjectInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var proj in compiled)
        {
            var relPath = !string.IsNullOrWhiteSpace(proj.Project.ProjectPath) && !string.IsNullOrWhiteSpace(repoRoot)
                ? Path.GetRelativePath(repoRoot, proj.Project.ProjectPath).Replace('\\', '/')
                : proj.Project.ProjectPath;
            projectsByName[proj.Project.AssemblyName] = new ObservedProjectInfo(proj.Project.AssemblyName, LanguageIds.Csharp, relPath);
        }

        foreach (var info in projectInfos)
        {
            projectsByName[info.ProjectName] = info;
            if (layersByProject.ContainsKey(info.ProjectName))
                continue;

            var layerSet = new HashSet<LayerId>();
            foreach (var fi in EnumerateBits(internalMask))
            {
                if (MatchesAssemblyPatterns(info.ProjectName, layers[fi]))
                {
                    layerSet.Add(layers[fi].Id);
                    layerProjectCounts[fi]++;
                }
            }

            if (layerSet.Count > 0)
                layersByProject[info.ProjectName] = layerSet;
        }

        var layerStats = new Dictionary<LayerId, ObservedLayerStats>();
        for (var i = 0; i < n; i++)
        {
            if (layerProjectCounts[i] > 0 || layerTypeCounts[i] > 0)
                layerStats[layers[i].Id] = new ObservedLayerStats(layerProjectCounts[i], layerTypeCounts[i]);
        }

        var observedEdges = new List<ObservedLayerEdge>();
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < n; j++)
            {
                if (i == j)
                    continue;

                var projs = edgeProjects[i, j];
                if (projs is null || projs.Count == 0)
                    continue;

                var projectNames = projs.OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToArray();
                var witnesses = edgeWitnesses[i, j]?.ToArray() ?? [];
                observedEdges.Add(new ObservedLayerEdge(layers[i].Id, layers[j].Id, projectNames, witnesses));
            }
        }

        var guardFindings = EvaluateGuards(options.Guards, compiled, layersByProject, repoRoot);

        return new ObservedArchitecture(
            engineName,
            compiled.Count,
            totalTypes,
            layerStats,
            observedEdges,
            new ObservedDependencyGraph(edgesByProject, layersByProject),
            [],
            projectsByName,
            guardFindings);
    }

    private static IReadOnlyList<ObservedGuardFinding> EvaluateGuards(
        IReadOnlyList<GuardRule>? guards,
        IReadOnlyList<CompiledProject> compiled,
        IReadOnlyDictionary<string, IReadOnlySet<LayerId>> layersByProject,
        string? repoRoot)
    {
        if (guards is null || guards.Count == 0)
            return [];

        var findings = new List<ObservedGuardFinding>();
        foreach (var guard in guards)
        {
            foreach (var proj in compiled)
            {
                var projName = proj.Project.AssemblyName;
                if (!layersByProject.TryGetValue(projName, out var layerIds) || !layerIds.Contains(guard.Scope))
                    continue;

                if (guard.Target is GuardTarget.SyntaxKinds skTarget)
                {
                    var kinds = new HashSet<SyntaxKind>();
                    foreach (var t in skTarget.kinds)
                    {
                        if (Enum.TryParse<SyntaxKind>(t, ignoreCase: true, out var sk))
                            kinds.Add(sk);
                    }
                    if (kinds.Count == 0)
                        continue;

                    foreach (var tree in proj.Compilation.SyntaxTrees)
                    {
                        var filePath = tree.FilePath ?? string.Empty;
                        if (string.IsNullOrWhiteSpace(filePath)
                            || filePath.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)
                            || filePath.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var relPath = RoslynSymbolHelpers.NormalizeAnchorFilePath(filePath, repoRoot);
                        var docRef = DocumentRef.NewFile(LogicalPath.Create(relPath));

                        var root = tree.GetRoot();
                        foreach (var token in root.DescendantTokens())
                        {
                            if (!kinds.Contains(token.Kind()))
                                continue;

                            var lineSpan = token.GetLocation().GetLineSpan();
                            var lineStart = lineSpan.StartLinePosition.Line + 1;
                            var lineEnd = lineSpan.EndLinePosition.Line + 1;
                            var member = ResolveEnclosingMemberName(token.Parent) ?? string.Empty;
                            var specAnchor = DependencySyntaxWalker.BuildCodeEditSpec(docRef, member, null, lineStart, lineEnd);
                            findings.Add(new ObservedGuardFinding(
                                guard.Id,
                                guard.Scope,
                                new ViolationWitness(projName, $"{token.Kind()} at {relPath}:{lineStart}", CodeEditAnchor: specAnchor)));
                        }

                        foreach (var node in root.DescendantNodes())
                        {
                            if (!kinds.Contains(node.Kind()))
                                continue;

                            var lineSpan = node.GetLocation().GetLineSpan();
                            var lineStart = lineSpan.StartLinePosition.Line + 1;
                            var lineEnd = lineSpan.EndLinePosition.Line + 1;
                            var member = ResolveEnclosingMemberName(node) ?? string.Empty;
                            var specAnchor = DependencySyntaxWalker.BuildCodeEditSpec(docRef, member, null, lineStart, lineEnd);
                            findings.Add(new ObservedGuardFinding(
                                guard.Id,
                                guard.Scope,
                                new ViolationWitness(projName, $"{node.Kind()} at {relPath}:{lineStart}", CodeEditAnchor: specAnchor)));
                        }
                    }
                }
                else if (guard.Target is GuardTarget.ApiSymbols apiTarget)
                {
                    foreach (var dep in proj.Dependencies)
                    {
                        var targetSym = dep.TargetFullName ?? dep.TargetNamespace ?? string.Empty;
                        if (string.IsNullOrWhiteSpace(targetSym))
                            continue;

                        if (apiTarget.patterns.Any(pat => LayerMatcher.MatchesNamespaceOrGlob(pat, targetSym)))
                        {
                            findings.Add(new ObservedGuardFinding(
                                guard.Id,
                                guard.Scope,
                                new ViolationWitness(projName, targetSym, CodeEditAnchor: dep.CodeEditSpec, FallbackLocation: dep.Detail)));
                        }
                    }
                }
            }
        }

        return findings;
    }

    private static string? ResolveEnclosingMemberName(SyntaxNode? node)
    {
        for (var cur = node; cur is not null; cur = cur.Parent)
        {
            switch (cur)
            {
                case MethodDeclarationSyntax m: return m.Identifier.Text;
                case ConstructorDeclarationSyntax c: return c.Identifier.Text;
                case PropertyDeclarationSyntax p: return p.Identifier.Text;
                case BaseTypeDeclarationSyntax t: return t.Identifier.Text;
            }
        }
        return null;
    }

    private static void RecordWitnesses(
        ulong fromMask,
        ulong toMask,
        bool isSameAsm,
        ulong assemblyLayerMask,
        ViolationWitness witness,
        int maxPerProject,
        int maxPerEdge,
        List<ViolationWitness>?[,] edgeWitnesses,
        HashSet<(string, string, string)>?[,] edgeWitnessSeen,
        Dictionary<(int From, int To), int> projWitnessCount)
    {
        foreach (var fi in EnumerateBits(fromMask))
        {
            var effectiveTo = toMask & ~(1UL << fi);
            if (isSameAsm && (assemblyLayerMask & (1UL << fi)) != 0)
                effectiveTo &= ~assemblyLayerMask;

            foreach (var ti in EnumerateBits(effectiveTo))
            {
                var samples = edgeWitnesses[fi, ti];
                if (samples is not null && samples.Count >= maxPerEdge)
                    continue;

                var qKey = (fi, ti);
                projWitnessCount.TryGetValue(qKey, out var used);
                if (used >= maxPerProject)
                    continue;

                samples ??= edgeWitnesses[fi, ti] = [];
                var seen = edgeWitnessSeen[fi, ti] ??= new HashSet<(string, string, string)>();
                if (seen.Add((witness.ProjectName, witness.FormatAnchor(), witness.TargetSymbol)))
                {
                    samples.Add(witness);
                    projWitnessCount[qKey] = used + 1;
                }
            }
        }
    }

    private static IEnumerable<int> EnumerateBits(ulong mask)
    {
        while (mask != 0)
        {
            var bitIndex = BitOperations.TrailingZeroCount(mask);
            yield return bitIndex;
            mask &= mask - 1;
        }
    }

    private static bool MatchesAssemblyPatterns(string asmName, LayerDef layer)
    {
        if (layer.Kind != LayerKind.Assembly)
            return false;
        foreach (var pat in layer.Patterns)
        {
            if (LayerMatcher.MatchesGlob(pat, asmName))
                return true;
        }
        return false;
    }

    private static string? EffectiveRoot(ArchitectureEngineOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.RepoRoot))
            return options.RepoRoot;
        if (!string.IsNullOrWhiteSpace(options.SolutionPath))
            return Path.GetDirectoryName(Path.GetFullPath(options.SolutionPath));
        return null;
    }

    private static bool MatchesProject(CompiledProject proj, LayerDef layer)
    {
        foreach (var pat in layer.Patterns)
        {
            switch (layer.Kind)
            {
                case LayerKind.Assembly:
                    if (LayerMatcher.MatchesGlob(pat, proj.Project.AssemblyName))
                        return true;
                    break;
                case LayerKind.Namespace:
                    if (LayerMatcher.MatchesNamespaceOrGlob(pat, proj.Project.RootNamespace))
                        return true;
                    if (proj.DeclaredTypes.Any(t =>
                        t.ContainingNamespace is { IsGlobalNamespace: false } ns
                        && LayerMatcher.MatchesNamespaceOrGlob(pat, ns.ToDisplayString())))
                    {
                        return true;
                    }
                    break;
            }
        }

        return false;
    }

    private static bool MatchesTarget(
        string? targetAssembly,
        string? targetNamespace,
        string? targetFullName,
        bool isUsingDirective,
        LayerDef layer)
    {
        foreach (var pat in layer.Patterns)
        {
            switch (layer.Kind)
            {
                case LayerKind.Assembly:
                    if (!string.IsNullOrEmpty(targetAssembly) && LayerMatcher.MatchesGlob(pat, targetAssembly))
                        return true;
                    break;
                case LayerKind.Namespace:
                case LayerKind.External:
                    if (!string.IsNullOrEmpty(targetNamespace) && LayerMatcher.MatchesNamespaceOrGlob(pat, targetNamespace))
                        return true;
                    if (!string.IsNullOrEmpty(targetAssembly) && LayerMatcher.MatchesGlob(pat, targetAssembly))
                        return true;
                    break;
                case LayerKind.Api:
                    if (!isUsingDirective
                        && !string.IsNullOrEmpty(targetFullName)
                        && LayerMatcher.MatchesNamespaceOrGlob(pat, targetFullName))
                    {
                        return true;
                    }
                    break;
            }
        }

        return false;
    }
}
