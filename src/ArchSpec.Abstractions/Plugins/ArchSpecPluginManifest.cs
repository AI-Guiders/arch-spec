namespace ArchSpec.Abstractions.Plugins;

public sealed class ArchSpecPluginManifest
{
    public string ActiveBundle { get; set; } = "standard";

    public List<ArchSpecBundleDefinition> Bundles { get; set; } = [];

    public List<ArchSpecPluginLoadEntry> Plugins { get; set; } = [];

    public string DefaultProviderId { get; set; } = "sqlserver";
}

public sealed class ArchSpecBundleDefinition
{
    public string Name { get; set; } = string.Empty;

    public List<string> Plugins { get; set; } = [];
}

public sealed class ArchSpecPluginLoadEntry
{
    public string Id { get; set; } = string.Empty;

    public string Assembly { get; set; } = string.Empty;

    public PluginTier Tier { get; set; } = PluginTier.Extended;

    public bool IsProvider { get; set; }
}
