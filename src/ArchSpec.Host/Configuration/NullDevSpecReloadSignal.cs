using ArchSpec.Abstractions.Viewer;

namespace ArchSpec.Host.Configuration;

internal sealed class NullDevSpecReloadSignal : IDevSpecReloadSignal
{
    public event Action? Changed
    {
        add { }
        remove { }
    }

    public void Notify()
    {
    }
}
