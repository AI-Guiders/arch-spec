using ArchSpec.Execution.Runtime;
using ArchSpec.Execution.Bootstrap;
using ArchSpec.Execution.Compilation;
using ArchSpec.Execution.Runtime.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Execution.Configuration;

/// <summary>Headless report platform DI (ADR-0099 B2/B4).</summary>
public static class ReportPlatformServiceCollectionExtensions
{
    public static IServiceCollection AddArchSpecReportPlatform(this IServiceCollection services)
    {
        services.TryAddSingleton<IReportCompiler, ReportCompiler>();
        services.TryAddScoped<ReportFieldOptionsLoader>();
        services.TryAddScoped<IReportSpecBootstrap, ReportSpecBootstrap>();
        return services;
    }
}
