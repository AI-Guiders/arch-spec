using ArchSpec.Abstractions.Viewer;
using ArchSpec.Architecture;
using ArchSpec.Architecture.Engines.ArchUnitNet;
using ArchSpec.Architecture.Engines.Roslyn;
using ArchSpec.Architecture.Render;
using AIGuiders.Platform.Modeling.Language.Parse.Core;
using ArchSpec.Architecture.DataAcquisition;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchSpec.Architecture.App;

public static class ArchitectureOracleServiceCollectionExtensions
{
    public static IServiceCollection AddArchitectureOracle(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ILanguageWorkspaceSource, DiskLanguageWorkspaceSource>();
        services.TryAddSingleton<IArchitectureSpecCompiler>(sp =>
            new ArchitectureSpecCompiler(sp.GetRequiredService<ILanguageWorkspaceSource>()));
        services.TryAddSingleton<IHostShellSlotProvider>(sp =>
            new EmbeddedHostShellSlotProvider(sp.GetRequiredService<IArchitectureSpecCompiler>()));

        services.TryAddSingleton<IAssemblyDiscovery, AssemblyDiscoveryDal>();
        services.TryAddSingleton<IRoslynProjectSource, RoslynSessionProjectSource>();
        services.AddSingleton<IArchitectureEngine, ArchUnitNetEngine>();
        services.AddSingleton<IArchitectureEngine, RoslynEngine>();
        services.TryAddSingleton<IArchitectureKernel, ArchitectureKernel>();

        services.AddSingleton<IArchitectureSceneRenderer, MermaidElkRenderer>();
        services.AddSingleton<IArchitectureSceneRenderer, MermaidArchitectureBetaRenderer>();
        services.TryAddSingleton<IArchitectureRenderPipeline, ArchitectureRenderPipeline>();

        services.TryAddSingleton<IAspecReversePlanner, AspecReversePlanner>();
        services.TryAddSingleton<IAspecScaffoldPlanner, AspecScaffoldPlanner>();
        services.TryAddSingleton<IScaffoldExecutor, DotNetScaffoldDal>();
        services.TryAddSingleton<ISolutionTopologySource, DotNetSlnxTopologySource>();
        services.TryAddSingleton<ArchitectureGraphExportService>();

        services.TryAddSingleton<ArchitectureOracleApp>();
        return services;
    }
}

internal sealed class EmbeddedHostShellSlotProvider(IArchitectureSpecCompiler compiler) : IHostShellSlotProvider
{
    private readonly Lazy<HostShellSpec> _shell = new(() => ArchboardCompiler.LoadEmbeddedHost(compiler));

    public IReadOnlyList<ViewerShellSlot> GetShellSlots() => _shell.Value.ShellSlots;
}
