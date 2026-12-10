using ArchSpec.Architecture;
using ArchSpec.Architecture.Engines.Roslyn;
using ArchSpec.Architecture.Render;
using ArchSpec.Architecture.App;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Architecture.Tests;

public sealed class ArchitectureOracleFixture : IDisposable
{
    private readonly ServiceProvider _provider;

    public ArchitectureOracleFixture()
    {
        _provider = new ServiceCollection()
            .AddArchitectureOracle()
            .BuildServiceProvider();

        RepoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        GuidersPlatformRoot = Path.GetFullPath(Path.Combine(RepoRoot, "..", "guiders-platform"));
        BuildConfiguration = DetectBuildConfiguration();
    }

    public string RepoRoot { get; }
    public string GuidersPlatformRoot { get; }
    public string? BuildConfiguration { get; }

    public IArchitectureSpecCompiler Compiler => _provider.GetRequiredService<IArchitectureSpecCompiler>();
    public IArchitectureKernel Kernel => _provider.GetRequiredService<IArchitectureKernel>();
    public IArchitectureRenderPipeline RenderPipeline => _provider.GetRequiredService<IArchitectureRenderPipeline>();
    public IAssemblyDiscovery AssemblyDiscovery => _provider.GetRequiredService<IAssemblyDiscovery>();
    public IAspecReversePlanner ReversePlanner => _provider.GetRequiredService<IAspecReversePlanner>();
    public IAspecScaffoldPlanner ScaffoldPlanner => _provider.GetRequiredService<IAspecScaffoldPlanner>();
    public IScaffoldExecutor ScaffoldExecutor => _provider.GetRequiredService<IScaffoldExecutor>();
    public ArchitectureOracleApp App => _provider.GetRequiredService<ArchitectureOracleApp>();

    public IArchitectureEngine GetEngine(string name) =>
        Kernel.ResolveEngines([name]).Single();

    public RoslynEngine RoslynEngine =>
        (RoslynEngine)GetEngine("roslyn");

    public string FixturePath(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "ASpec", fileName);

    public string RepoSpecPath(string fileName) =>
        Path.Combine(RepoRoot, "specs", fileName);

    public ArchitectureSpec LoadFixtureSpec(string fileName) =>
        Compiler.CompileFile(FixturePath(fileName));

    public EngineReport VerifyWith(string engineName, ArchitectureSpec spec, ArchitectureEngineOptions options) =>
        new ArchitecturePolicy(spec).Evaluate(GetEngine(engineName).Observe(spec.Layers, options));

    public void Dispose() => _provider.Dispose();

    private static string? DetectBuildConfiguration()
    {
        var tfmDir = Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var cfgDir = tfmDir is null ? null : Path.GetFileName(Path.GetDirectoryName(tfmDir));
        return cfgDir is "Debug" or "Release" ? cfgDir : null;
    }
}
