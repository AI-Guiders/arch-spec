namespace ArchSpec.Architecture;

public sealed record ScaffoldOptions(
    string? SolutionName = null,
    string TargetFramework = "net11.0",
    string SourceFolder = "src");

public sealed record ScaffoldProject(
    LayerId LayerId,
    string ProjectName,
    string RelativeProjectPath,
    string TargetFramework);

public sealed record ScaffoldReference(
    string FromProject,
    string ToProject);

public sealed record ScaffoldPlan(
    string SolutionName,
    string SolutionRelativePath,
    string SourceFolder,
    string TargetFramework,
    IReadOnlyList<ScaffoldProject> Projects,
    IReadOnlyList<ScaffoldReference> References);

public interface IAspecScaffoldPlanner
{
    ScaffoldPlan BuildFromSpec(ArchitectureSpec spec, ScaffoldOptions? options = null);
}

public sealed class AspecScaffoldPlanner : IAspecScaffoldPlanner
{
    public ScaffoldPlan BuildFromSpec(ArchitectureSpec spec, ScaffoldOptions? options = null)
    {
        options ??= new ScaffoldOptions();
        if (spec.HasErrors)
            throw new InvalidOperationException("Cannot scaffold from an ASpec with compilation/invariant errors.");

        var assemblyLayers = spec.Layers
            .Where(l => l.Kind == LayerKind.Assembly)
            .ToArray();

        var solBaseName = !string.IsNullOrWhiteSpace(options.SolutionName)
            ? options.SolutionName.Trim()
            : ToPascalIdentifier(spec.Namespace ?? spec.Name);

        var srcDir = string.IsNullOrWhiteSpace(options.SourceFolder)
            ? "src"
            : options.SourceFolder.Trim().Trim('/', '\\');

        var projectNameByLayer = new Dictionary<LayerId, string>();
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var projects = new List<ScaffoldProject>(assemblyLayers.Length);

        foreach (var layer in assemblyLayers)
        {
            var rawName = DeriveProjectName(layer, solBaseName);
            var uniqueName = rawName;
            var suffix = 2;
            while (!usedNames.Add(uniqueName))
                uniqueName = $"{rawName}.{suffix++}";

            projectNameByLayer[layer.Id] = uniqueName;
            projects.Add(new ScaffoldProject(
                layer.Id,
                uniqueName,
                $"{srcDir}/{uniqueName}/{uniqueName}.csproj",
                options.TargetFramework));
        }

        var references = new List<ScaffoldReference>();
        var seenRefs = new HashSet<(string From, string To)>(RefPairComparer.OrdinalIgnoreCase);

        foreach (var allow in spec.AllowRules)
        {
            if (allow.From.Equals(allow.To))
                continue;
            if (!projectNameByLayer.TryGetValue(allow.From, out var fromProj)
                || !projectNameByLayer.TryGetValue(allow.To, out var toProj))
            {
                continue;
            }

            if (seenRefs.Add((fromProj, toProj)))
                references.Add(new ScaffoldReference(fromProj, toProj));
        }

        return new ScaffoldPlan(
            solBaseName,
            $"{solBaseName}.slnx",
            srcDir,
            options.TargetFramework,
            projects,
            references);
    }

    private static string DeriveProjectName(LayerDef layer, string defaultPrefix)
    {
        var exact = layer.Patterns.FirstOrDefault(p => !p.Contains('*') && !p.Contains('?'));
        if (!string.IsNullOrWhiteSpace(exact))
            return exact.Trim();

        var first = layer.Patterns.FirstOrDefault()?.Trim() ?? "";
        var stripped = first.Replace(".*", "", StringComparison.Ordinal)
            .Replace("*", "", StringComparison.Ordinal)
            .Replace("?", "", StringComparison.Ordinal)
            .Trim('.');

        if (!string.IsNullOrWhiteSpace(stripped))
            return stripped;

        return $"{defaultPrefix}.{ToPascalIdentifier(layer.Id.Value)}";
    }

    private static string ToPascalIdentifier(string raw)
    {
        var parts = raw.Split(['.', '_', '-', ' '], StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p[1..] : "")));
    }

    private sealed class RefPairComparer : IEqualityComparer<(string From, string To)>
    {
        public static readonly RefPairComparer OrdinalIgnoreCase = new();

        public bool Equals((string From, string To) x, (string From, string To) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.From, y.From)
            && StringComparer.OrdinalIgnoreCase.Equals(x.To, y.To);

        public int GetHashCode((string From, string To) obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.From),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.To));
    }
}
