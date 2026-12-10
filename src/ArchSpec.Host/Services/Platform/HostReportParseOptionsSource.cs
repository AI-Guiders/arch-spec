using ArchSpec.Execution.Runtime.Platform;
using ArchSpec.Composition.Plugins;

using ArchSpec.Execution.Runtime;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Host.Services.Platform;

public sealed class HostReportParseOptionsSource(ArchSpecParseOptionsProvider inner) : IReportParseOptionsSource
{
    public ArchSpecParseOptions CreateOptions() => inner.CreateOptions();
}
