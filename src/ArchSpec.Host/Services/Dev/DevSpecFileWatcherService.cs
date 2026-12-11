using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Dev;

public sealed class DevSpecFileWatcherService(
    IWebHostEnvironment environment,
    ArchSpecHostContext hostContext,
    DevSpecReloadNotifier reloadNotifier,
    ILogger<DevSpecFileWatcherService> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment())
        {
            return Task.CompletedTask;
        }

        var specDir = hostContext.DefaultSpecDirectory;
        if (string.IsNullOrWhiteSpace(specDir) || !Directory.Exists(specDir))
        {
            return Task.CompletedTask;
        }

        var watcher = new FileSystemWatcher(specDir)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
        };

        watcher.Changed += (_, e) => OnSpecFileChanged(e.FullPath);
        watcher.Created += (_, e) => OnSpecFileChanged(e.FullPath);
        watcher.Renamed += (_, e) => OnSpecFileChanged(e.FullPath);
        watcher.EnableRaisingEvents = true;

        stoppingToken.Register(() =>
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        });

        logger.LogInformation("Dev file watcher: watching {Directory}", specDir);
        return Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private void OnSpecFileChanged(string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return;
        }

        var ext = Path.GetExtension(fullPath);
        if (!ext.Equals(".as", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".asproj", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".toml", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        logger.LogInformation("Dev file watcher: {File} changed, requesting reload", Path.GetFileName(fullPath));
        reloadNotifier.Notify();
    }
}
