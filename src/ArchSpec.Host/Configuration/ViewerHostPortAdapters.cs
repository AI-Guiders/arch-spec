using ArchSpec.Abstractions.Viewer;
using ArchSpec.Host.Services.Dev;
using ArchSpec.Surface.Blazor.Services.Presentation;
using ArchSpec.Host.Services.Settings;

namespace ArchSpec.Host.Configuration;

internal sealed class CatalogUsageClientAdapter(CatalogUsageService inner) : ICatalogUsageClient
{
    public string GetOrCreateClientId(HttpContext? httpContext) => inner.GetOrCreateClientId(httpContext);

    public string? ResolvePreferredEntryId(string clientId, string catalogDefaultEntryId) =>
        inner.ResolvePreferredEntryId(clientId, catalogDefaultEntryId);

    public void RecordSelection(string clientId, string entryId) => inner.RecordSelection(clientId, entryId);
}

internal sealed class DevSpecReloadSignalAdapter(DevSpecReloadNotifier inner) : IDevSpecReloadSignal
{
    public event Action? Changed
    {
        add => inner.Changed += value;
        remove => inner.Changed -= value;
    }

    public void Notify() => inner.Notify();
}

internal sealed class ViewerExternalLinksProviderAdapter(HostExternalLinksProvider inner) : IViewerExternalLinksProvider
{
    public IReadOnlyList<ViewerExternalLink> ForStartupRuntime() =>
        inner.ForStartupRuntime()
            .Select(link => new ViewerExternalLink(link.Label, link.Url, link.Target, link.Topbar, link.Settings))
            .ToList();
}

internal sealed class ViewerShellChromeAdapter(HostShellBootstrap shell) : IViewerShellChrome
{
    public string ProductTitle => shell.ProductTitle;

    public string CatalogLabel => shell.CatalogLabel;

    public IReadOnlyList<ViewerShellSlot> ShellSlots => shell.ShellSlots;

    public bool ShowsSurface(string surface) => shell.ShowsSurface(surface);

    public ViewerMenuPolicy Menu => shell.Menu;
}

internal sealed class ViewerPresentationOptionsAdapter(ArchSpecTomlRoot bootstrap) : IViewerPresentationOptions
{
    public string? Language => bootstrap.Presentation.Language;

    public string ColorScheme => bootstrap.Presentation.ColorScheme;

    public string LargeFieldFilterLayout => bootstrap.Presentation.LargeFieldFilterLayout;
}
