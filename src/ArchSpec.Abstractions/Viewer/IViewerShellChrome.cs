namespace ArchSpec.Abstractions.Viewer;

/// <summary>Shell slot ids: chrome slots + the content slot, from the host shell layout.</summary>
public static class ViewerShellSlotIds
{
    public const string Brand = "brand";
    public const string Nav = "nav";
    public const string Toolbar = "toolbar";
    public const string ToolbarActions = "toolbar_actions";
    public const string ExternalLinks = "external_links";
    public const string Help = "help";
    public const string Settings = "settings";
    public const string Content = "content";
}

/// <summary>One shell grid slot: slot id plus grid placement (row/col/span).</summary>
public sealed record ViewerShellSlot(string SlotId, int Row, int Col, int Span);

public interface IHostShellSlotProvider
{
    IReadOnlyList<ViewerShellSlot> GetShellSlots();
}

/// <summary>Host shell chrome configuration.</summary>
public interface IViewerShellChrome
{
    string ProductTitle { get; }

    IReadOnlyList<ViewerShellSlot> ShellSlots { get; }

    bool ShowsSurface(string surface);
}

public interface IViewerPresentationOptions
{
    string? Language { get; }

    string ColorScheme { get; }
}
