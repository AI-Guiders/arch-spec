using System.Xml.Linq;
using ArchSpec.Architecture;

namespace ArchSpec.Architecture.DataAcquisition;

public sealed class AssemblyDiscoveryDal : IAssemblyDiscovery
{
    private static readonly string[] TreeRoots = ["src", "plugins", "connectors", "publishing"];

    public IReadOnlyList<string> DiscoverFromDirectory(string dir)
    {
        if (!Directory.Exists(dir))
            throw new DirectoryNotFoundException($"Assemblies directory not found: '{dir}'.");

        return Directory.EnumerateFiles(dir, "*.dll", SearchOption.TopDirectoryOnly)
            .Where(p => !p.EndsWith(".resources.dll", StringComparison.OrdinalIgnoreCase))
            .Where(p =>
            {
                var name = Path.GetFileNameWithoutExtension(p);
                return !name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("xunit.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("ArchUnitNET.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("FSharp.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("NuGet.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("testhost", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(name, "Newtonsoft.Json", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(name, "Tomlyn", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(name, "YamlDotNet", StringComparison.OrdinalIgnoreCase);
            })
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IReadOnlyList<string> DiscoverFromRepoRoot(string repoRoot, string? preferredConfig = null)
    {
        if (!Directory.Exists(repoRoot))
            throw new DirectoryNotFoundException($"Repository root not found: '{repoRoot}'.");

        var existingRoots = TreeRoots
            .Select(r => Path.Combine(repoRoot, r))
            .Where(Directory.Exists)
            .ToArray();

        if (existingRoots.Length == 0)
            return DiscoverFromDirectory(repoRoot);

        var configOrder = string.IsNullOrWhiteSpace(preferredConfig)
            ? new[] { "Debug", "Release" }
            : [preferredConfig, string.Equals(preferredConfig, "Release", StringComparison.OrdinalIgnoreCase) ? "Debug" : "Release"];

        var byAssemblyName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rootDir in existingRoots)
        {
            var projectFiles = Directory.EnumerateFiles(rootDir, "*.*proj", SearchOption.AllDirectories)
                .Where(p => p.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
                         || p.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase);

            foreach (var projFile in projectFiles)
            {
                var projectDir = Path.GetDirectoryName(projFile)!;
                var asmName = ReadAssemblyName(projFile);

                string? foundDll = null;
                foreach (var cfg in configOrder)
                {
                    var candidate = Path.Combine(projectDir, "bin", cfg, "net11.0", asmName + ".dll");
                    if (File.Exists(candidate))
                    {
                        foundDll = candidate;
                        break;
                    }
                }

                if (foundDll is null)
                    continue;

                byAssemblyName[asmName] = foundDll;

                var binDir = Path.GetDirectoryName(foundDll)!;
                foreach (var siblingDll in Directory.EnumerateFiles(binDir, "AIGuiders.Platform.Modeling.*.dll"))
                {
                    var sibName = Path.GetFileNameWithoutExtension(siblingDll);
                    byAssemblyName.TryAdd(sibName, siblingDll);
                }
            }
        }

        return byAssemblyName.Values
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IReadOnlyDictionary<string, string> IndexAssembliesInDirectories(IReadOnlyList<string> directories)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in directories)
        {
            if (!Directory.Exists(dir))
                continue;
            foreach (var dll in Directory.EnumerateFiles(dir, "*.dll"))
            {
                var name = Path.GetFileNameWithoutExtension(dll);
                map.TryAdd(name, dll);
            }
        }
        return map;
    }

    private static string ReadAssemblyName(string projPath)
    {
        var fallback = Path.GetFileNameWithoutExtension(projPath);
        try
        {
            var doc = XDocument.Load(projPath);
            var asm = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "AssemblyName")?.Value.Trim();
            return string.IsNullOrWhiteSpace(asm) ? fallback : asm;
        }
        catch
        {
            return fallback;
        }
    }
}
