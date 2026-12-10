using ArchSpec.Execution.Parsing;
using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Abstractions;

public interface IHostBootstrap
{
    ArchSpecTomlRoot LoadBootstrap(IHostEnvironment environment);

    (ArchSpecTomlRoot Bootstrap, HostShellBootstrap HostShell) LoadBootstrapWithHost(IHostEnvironment environment);

    CatalogBootstrap LoadCatalog(ArchSpecTomlRoot bootstrap, string contentRoot);

    string ResolveActiveSpecFullPath(CatalogBootstrap catalog, string? catalogEntryId = null);

    ArchSpecTomlRoot Load(IHostEnvironment environment);

    ArchSpecAccessOptions LoadAccessOptions(IHostEnvironment environment);
}
