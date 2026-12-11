namespace ArchSpec.Host.Configuration;

public sealed class ArchSpecTomlRoot
{
    public HostTomlSection Host { get; set; } = new();

    public AccessTomlSection Access { get; set; } = new();

    public PresentationTomlSection Presentation { get; set; } = new();

    public PluginsTomlSection Plugins { get; set; } = new();

    public List<ExternalLinkTomlEntry> Links { get; set; } = [];
}

public sealed class ExternalLinkTomlEntry
{
    public string Id { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string Target { get; set; } = string.Empty;

    public bool? Topbar { get; set; }

    public bool? Settings { get; set; }
}

public sealed class HostTomlSection
{
    public string ServiceName { get; set; } = string.Empty;

    public string ProductTitle { get; set; } = "ArchSpec";

    public string SpecDirectory { get; set; } = string.Empty;
}

public sealed class PresentationTomlSection
{
    public string ColorScheme { get; set; } = "dark";

    public string Language { get; set; } = "ru-RU";

    public string RenderStack { get; set; } = "selfmade";
}

public sealed class AccessTomlSection
{
    public string ApiKey { get; set; } = string.Empty;
}

public sealed class PluginsTomlSection
{
    public string ActiveBundle { get; set; } = "standard";

    public List<PluginBundleTomlEntry> Bundles { get; set; } = [];

    public List<PluginLoadTomlEntry> Load { get; set; } = [];
}

public sealed class PluginBundleTomlEntry
{
    public string Name { get; set; } = string.Empty;

    public List<string> Plugins { get; set; } = [];
}

public sealed class PluginLoadTomlEntry
{
    public string Id { get; set; } = string.Empty;

    public string Assembly { get; set; } = string.Empty;

    public string Tier { get; set; } = "extended";
}
