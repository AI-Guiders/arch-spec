using ArchSpec.Architecture;

namespace ArchSpec.Architecture.App;

internal sealed record CliOptions(
    Dictionary<string, string> Values,
    HashSet<string> Flags)
{
    public string? LangPath => Get("--lang");
    public string? Format => Get("--fmt");
    public string? EmitFormat => Get("--emit");
    public string? OutPath => Get("--out");
    public string? LayerFilter => Get("--layer");
    public bool Actual => Flags.Contains("--actual");
    public bool Split => Flags.Contains("--split");
    public bool HasFlag(string flag) => Flags.Contains(flag);

    public ColorByAxis? ColorByOverride
    {
        get
        {
            var raw = Get("--color-by");
            if (string.IsNullOrWhiteSpace(raw))
                return null;
            return raw.Trim().ToLowerInvariant() switch
            {
                "role" => ColorByAxis.Role,
                "kind" => ColorByAxis.Kind,
                "group" => ColorByAxis.Group,
                "layer" => ColorByAxis.Layer,
                _ => throw new ArgumentException($"Invalid --color-by '{raw}'. Expected: role | kind | group | layer."),
            };
        }
    }

    public string Require(string flag) =>
        Get(flag) ?? throw new ArgumentException($"Missing required option {flag}.");

    public string? Get(string flag) =>
        Values.TryGetValue(flag, out var v) ? v : null;

    public ArchitectureKernelRequest ToKernelRequest(
        IArchitectureKernel kernel,
        IAssemblyDiscovery discovery)
    {
        var engineRaw = Get("--engine") ?? "archunitnet";
        var root = Get("--root");
        var solution = Get("--solution");
        var assembliesDir = Get("--assemblies");
        var config = Get("--configuration");

        var resolvedEngines = kernel.ResolveEngines([engineRaw]);
        IReadOnlyList<string> assemblyPaths = [];
        if (resolvedEngines.Any(e => e.RequiresCompiledAssemblies))
        {
            assemblyPaths =
                !string.IsNullOrWhiteSpace(assembliesDir)
                    ? discovery.DiscoverFromDirectory(assembliesDir)
                    : !string.IsNullOrWhiteSpace(root)
                        ? discovery.DiscoverFromRepoRoot(root, config)
                        : throw new ArgumentException("Either --root <repoRoot> or --assemblies <dir> is required.");
        }

        if (resolvedEngines.Any(e => !e.RequiresCompiledAssemblies)
            && string.IsNullOrWhiteSpace(root)
            && string.IsNullOrWhiteSpace(solution))
        {
            throw new ArgumentException("--root <repoRoot> or --solution <slnx|sln> is required for roslyn engine.");
        }

        var focusRaw = Get("--focus");
        (LayerId From, LayerId To)? focus = null;
        if (!string.IsNullOrWhiteSpace(focusRaw))
        {
            var sep = focusRaw.IndexOf("->", StringComparison.Ordinal);
            if (sep <= 0 || sep >= focusRaw.Length - 2)
                throw new ArgumentException($"Invalid --focus '{focusRaw}'. Expected '<from>-><to>'.");
            focus = (new LayerId(focusRaw[..sep]), new LayerId(focusRaw[(sep + 2)..]));
        }

        return new ArchitectureKernelRequest(
            Engines: [engineRaw],
            AssemblyPaths: assemblyPaths,
            RepoRoot: root,
            SolutionPath: solution,
            Configuration: config,
            FocusEdge: focus,
            AllAnchors: Flags.Contains("--all-anchors"),
            IncludeAllowed: Flags.Contains("--all"),
            ColorByOverride: ColorByOverride);
    }

    public static CliOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var flags = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 1; i < args.Length; i++)
        {
            var tok = args[i];
            if (tok is "--actual" or "--all" or "--all-anchors" or "--overwrite" or "--split")
            {
                flags.Add(tok);
            }
            else if (tok.StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length)
            {
                values[tok] = args[++i];
            }
        }

        return new CliOptions(values, flags);
    }
}
