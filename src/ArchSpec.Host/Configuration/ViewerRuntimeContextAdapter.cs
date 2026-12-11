using ArchSpec.Abstractions.Hosting;

namespace ArchSpec.Host.Configuration;

internal sealed class ViewerRuntimeContextAdapter(ArchSpecHostContext hostContext) : IViewerRuntimeContext
{
    public string DefaultSpecDirectory => hostContext.DefaultSpecDirectory;
}
