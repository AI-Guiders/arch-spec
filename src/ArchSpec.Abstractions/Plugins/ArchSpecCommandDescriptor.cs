namespace ArchSpec.Abstractions.Plugins;

/// <summary>Slash command descriptor for plugin catalog merge (ARCHSPEC-ADR-0043 W4).</summary>
public sealed record ArchSpecCommandDescriptor(
    string PluginId,
    string CommandId,
    string Path,
    string? Help = null,
    string ArgTail = "required",
    IReadOnlyList<string>? PathAliases = null,
    string? Group = null);
