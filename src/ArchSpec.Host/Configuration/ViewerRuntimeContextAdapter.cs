using ArchSpec.Abstractions.Hosting;

namespace ArchSpec.Host.Configuration;

internal sealed class ViewerRuntimeContextAdapter(
    ArchSpecHostContext hostContext,
    ArchSpecTomlRoot bootstrap) : IViewerRuntimeContext
{
    public string StartupRuntimeConfigPath => hostContext.StartupRuntimeConfigPath;

    public string CatalogFullPath => hostContext.Catalog.FullPath;

    public string DefaultSpecDirectory => hostContext.DefaultSpecDirectory;

    public IReadOnlyDictionary<string, string> ReportTimeSettings =>
        bootstrap.ReportTime.ToSettingsDictionary();
}
