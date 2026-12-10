using ArchSpec.Abstractions.Plugins;
using ArchSpec.Abstractions.Viewer;
using ArchSpec.Composition.Plugins;

namespace ArchSpec.Composition;

public sealed class ViewerPluginHost(ArchSpecContributorRegistry contributors, ArchSpecPluginCapabilities capabilities)
    : IViewerPluginHost
{
    public IArchSpecContributorRegistry Contributors => contributors;

    public ArchSpecPluginCapabilities Capabilities => capabilities;
}
