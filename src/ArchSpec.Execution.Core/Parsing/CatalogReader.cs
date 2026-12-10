
namespace ArchSpec.Execution.Parsing;

public static class CatalogReader
{
    public static CatalogDocument Parse(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return ArchSpecParser.ParseCatalog(text);
    }

    public static CatalogDocument ParseFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Catalog file not found.", path);
        }

        return Parse(File.ReadAllText(path));
    }

    public static string ResolveEntrySpecPath(string catalogFullPath, string archspecReference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogFullPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(archspecReference);

        var catalogDir = Path.GetDirectoryName(catalogFullPath)!;
        var searchDirs = new[]
        {
            catalogDir,
            Path.GetFullPath(Path.Combine(catalogDir, "..")),
        };

        foreach (var dir in searchDirs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (Directory.Exists(dir))
            {
                var idx = ArchSpec.Modeling.Parse.Document.UnitIndexModule.build(dir);
                var unitHit = idx.TryFindUnit("dashboard", archspecReference)
                    ?? idx.TryFindUnit("section", archspecReference);
                if (unitHit is not null && File.Exists(unitHit.Value.Path))
                {
                    return Path.GetFullPath(unitHit.Value.Path);
                }
            }

            var path = Path.GetFullPath(Path.Combine(dir, archspecReference));
            if (File.Exists(path))
            {
                return path;
            }

            var withDs = path.EndsWith(".ds", StringComparison.OrdinalIgnoreCase) ? path : path + ".ds";
            if (File.Exists(withDs))
            {
                return withDs;
            }
        }

        throw new FileNotFoundException(
            $"Catalog entry archspec not found: '{archspecReference}' (catalog: {catalogFullPath}).",
            archspecReference);
    }
}
