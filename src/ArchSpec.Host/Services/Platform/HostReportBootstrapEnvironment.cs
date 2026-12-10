using ArchSpec.Execution.Runtime.Platform;
using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Platform;

public sealed class HostReportBootstrapEnvironment(ArchSpecHostContext hostContext) : IReportBootstrapEnvironment
{
    public string DefaultSpecDirectory => hostContext.DefaultSpecDirectory;
}
