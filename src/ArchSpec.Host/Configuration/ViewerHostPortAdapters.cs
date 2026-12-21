using ArchSpec.Abstractions.Viewer;
using ArchSpec.Host.Services.Dev;
using ArchSpec.Surface.Blazor.Services.Presentation;

namespace ArchSpec.Host.Configuration;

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

internal sealed class ViewerShellChromeAdapter(
    ArchSpecHostContext context,
    IHostShellSlotProvider slotProvider) : IViewerShellChrome
{
    public string ProductTitle => context.ProductTitle;

    public IReadOnlyList<ViewerShellSlot> ShellSlots => slotProvider.GetShellSlots();

    public bool ShowsSurface(string surface) => true;
}

internal sealed class ViewerPresentationOptionsAdapter(ArchSpecTomlRoot bootstrap) : IViewerPresentationOptions
{
    public string? Language => bootstrap.Presentation.Language;

    public string ColorScheme => bootstrap.Presentation.ColorScheme;
}
