using AIGuiders.Platform.Modeling.Core.Identity;
using AIGuiders.Platform.Modeling.LanguageIntelligence.Relations;
using AIGuiders.Platform.Modeling.Paths;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ArchSpec.Architecture.Engines.Roslyn;

public sealed record RoslynSourceFile(
    string Path,
    string Text,
    bool IsGenerated = false);

public sealed record RoslynSourceProject(
    string AssemblyName,
    string RootNamespace,
    string? ProjectPath,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<string> PackageReferences,
    IReadOnlyList<RoslynSourceFile> Sources,
    IReadOnlyList<string> MetadataReferencePaths,
    ProjectId? Id = null,
    IReadOnlyList<ProjectId>? ProjectReferenceIds = null)
{
    public ProjectId EffectiveId =>
        Id ?? ProjectIdModule.create(LogicalPath.Create(AssemblyName));
}

public interface IRoslynProjectSource
{
    IReadOnlyList<RoslynSourceProject> ResolveProjects(ArchitectureEngineOptions options);
    IReadOnlyList<string> GetTrustedPlatformAssemblyPaths();
    IReadOnlyList<ObservedProjectInfo> ResolveProjectInfos(ArchitectureEngineOptions options) => [];
}

internal sealed record CompiledProject(
    RoslynSourceProject Project,
    CSharpCompilation Compilation,
    IReadOnlyList<INamedTypeSymbol> DeclaredTypes,
    IReadOnlyList<SymbolDependency> Dependencies);

internal sealed record SymbolDependency(
    string? TargetAssembly,
    string? TargetNamespace,
    string? TargetFullName,
    bool IsUsingDirective,
    RelationSpec CodeEditSpec,
    string Detail);
