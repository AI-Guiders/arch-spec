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

internal sealed class ViewerShellChromeAdapter(ArchSpecHostContext context) : IViewerShellChrome
{
    private static readonly IReadOnlyList<ViewerShellSlot> DefaultSlots =
    [
        new ViewerShellSlot(ViewerShellSlotIds.Brand, 0, 0, 1),
        new ViewerShellSlot(ViewerShellSlotIds.Nav, 0, 1, 1),
        new ViewerShellSlot(".", 0, 2, 1),
        new ViewerShellSlot(ViewerShellSlotIds.ExternalLinks, 0, 3, 1),
        new ViewerShellSlot(ViewerShellSlotIds.Help, 0, 4, 1),
        new ViewerShellSlot(ViewerShellSlotIds.Settings, 0, 5, 1),
        new ViewerShellSlot(ViewerShellSlotIds.Content, 1, 0, 1),
    ];

    public string ProductTitle => context.ProductTitle;

    public IReadOnlyList<ViewerShellSlot> ShellSlots => DefaultSlots;

    public bool ShowsSurface(string surface) => true;
}

internal sealed class ViewerPresentationOptionsAdapter(ArchSpecTomlRoot bootstrap) : IViewerPresentationOptions
{
    public string? Language => bootstrap.Presentation.Language;

    public string ColorScheme => bootstrap.Presentation.ColorScheme;
}
