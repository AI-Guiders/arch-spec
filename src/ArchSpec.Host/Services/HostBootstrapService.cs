using ArchSpec.Host.Configuration;
using ArchSpec.Host.Security;
using ArchSpec.Host.Services.Abstractions;

namespace ArchSpec.Host.Services;

public sealed class HostBootstrapService(IArchSpecTomlLoader tomlLoader) : IHostBootstrap
{
    public ArchSpecTomlRoot Load(IHostEnvironment environment)
    {
        var contentRoot = environment.ContentRootPath;
        var root = new ArchSpecTomlRoot();

        foreach (var fileName in new[] { "archspec.toml", "dash-spec.toml", "archspec.dev.toml", "dash-spec.dev.toml", "archspec.local.toml", "dash-spec.local.toml" })
        {
            var path = Path.Combine(contentRoot, fileName);
            if (File.Exists(path))
            {
                root = tomlLoader.Merge(root, tomlLoader.LoadFile(path));
            }
        }

        return root;
    }

    public ArchSpecAccessOptions LoadAccessOptions(IHostEnvironment environment)
    {
        var root = Load(environment);
        return new ArchSpecAccessOptions { ApiKey = root.Access.ApiKey };
    }
}
