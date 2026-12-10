using ArchSpec.Execution.Runtime.Platform;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Host.Services.Abstractions;

namespace ArchSpec.Host.Services.Platform;

public sealed class HostReportRuntimePaths(IHostPathResolver paths) : IReportRuntimePaths
{
    public string ResolveRuntimeConfigPath(string specFullPath, string specText, string defaultSpecDirectory) =>
        paths.ResolveRuntimeConfigPath(specFullPath, specText, defaultSpecDirectory);
}
