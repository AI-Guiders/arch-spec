using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Abstractions;

public interface IGitCatalogSynchronizer
{
    bool PrepareDeferredSync(ArchSpecTomlRoot bootstrap);

    bool TryApply(ArchSpecTomlRoot bootstrap, string contentRoot);

    string SyncRepository(CatalogGitTomlSection git, string cacheDir);

    string ResolveCacheDirectory(CatalogGitTomlSection git, string contentRoot);
}
