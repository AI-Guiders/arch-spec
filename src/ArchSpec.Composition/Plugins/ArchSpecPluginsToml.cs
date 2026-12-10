using System.Text.Json;
using ArchSpec.Abstractions.Plugins;
using Tomlyn;

namespace ArchSpec.Composition.Plugins;

/// <summary>
/// Reads the <c>[plugins]</c> section of a <c>dash-spec.toml</c> into the activation manifest
/// (ADR-0117 step 3): the vocabulary source for roots that do not carry the full Host TOML
/// root (dsc CLI). Host keeps its typed root for the rest of the sections; both produce the
/// same <see cref="ArchSpecPluginManifest"/>.
/// </summary>
public static class ArchSpecPluginsToml
{
    private static readonly TomlSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static ArchSpecPluginManifest Read(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("ArchSpec plugin policy TOML not found.", path);
        }

        return ReadString(File.ReadAllText(path));
    }

    public static ArchSpecPluginManifest ReadString(string tomlText)
    {
        var root = TomlSerializer.Deserialize<PluginsTomlRoot>(tomlText, SerializerOptions) ?? new();
        var section = root.Plugins ?? new();

        return new ArchSpecPluginManifest
        {
            ActiveBundle = string.IsNullOrWhiteSpace(section.ActiveBundle) ? "standard" : section.ActiveBundle,
            DefaultProviderId = string.IsNullOrWhiteSpace(section.DefaultProviderId)
                ? "sqlserver"
                : section.DefaultProviderId,
            Bundles = section.Bundles.Select(x => new ArchSpecBundleDefinition
                {
                    Name = x.Name,
                    Plugins = x.Plugins,
                })
                .ToList(),
            Plugins = section.Load.Select(x => new ArchSpecPluginLoadEntry
                {
                    Id = x.Id,
                    Assembly = x.Assembly ?? string.Empty,
                    Tier = ParseTier(x.Tier),
                    IsProvider = x.IsProvider,
                })
                .ToList(),
        };
    }

    private static PluginTier ParseTier(string? raw) =>
        raw?.ToLowerInvariant() switch
        {
            "core" => PluginTier.Core,
            "product" => PluginTier.Product,
            _ => PluginTier.Extended,
        };

    private sealed class PluginsTomlRoot
    {
        public PluginsTomlSection? Plugins { get; set; }
    }

    private sealed class PluginsTomlSection
    {
        public string? ActiveBundle { get; set; }

        public string? DefaultProviderId { get; set; }

        public List<PluginsTomlBundle> Bundles { get; set; } = [];

        public List<PluginsTomlLoad> Load { get; set; } = [];
    }

    private sealed class PluginsTomlBundle
    {
        public string Name { get; set; } = string.Empty;

        public List<string> Plugins { get; set; } = [];
    }

    private sealed class PluginsTomlLoad
    {
        public string Id { get; set; } = string.Empty;

        public string? Assembly { get; set; }

        public string? Tier { get; set; }

        public bool IsProvider { get; set; }
    }
}
