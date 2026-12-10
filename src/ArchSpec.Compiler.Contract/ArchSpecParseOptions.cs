using ArchSpec.Abstractions.Plugins;


namespace ArchSpec.Compiler.Contract;

public sealed class ArchSpecParseOptions
{
    public static ArchSpecParseOptions Default { get; } = new();

    /// <summary>Editor/LSP: per-file validation, builtin extension blocks, no tab archspec merge.</summary>
    public static ArchSpecParseOptions Editor { get; } = new()
    {
        MergeReferencedTabModules = false,
        ExtensionBlockKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "views" },
    };

    public bool MergeReferencedTabModules { get; init; } = true;

    /// <summary>Block keywords registered by plugin extensions (e.g. <c>views</c>).</summary>
    public IReadOnlySet<string> ExtensionBlockKeywords { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> ExtensionBlockPluginIds { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<PhraseTemplateDescriptor> PhraseTemplates { get; init; } = [];

    public IReadOnlySet<string> KnownActionHandlers { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlySet<string> KnownInteractionHandlers { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Click sources declared by viz plugins (ADR-0107): the `on &lt;source&gt; click` vocabulary.</summary>
    public IReadOnlySet<string> KnownClickSources { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Presentation properties declared by plugins (the plugin vocabulary for
    /// <c>presentation</c>/<c>chrome</c> blocks — on top of the engine's core list).
    /// A property unknown to the engine AND every active plugin is a loud parse error.</summary>
    public IReadOnlySet<string> KnownPresentationProperties { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);
}
