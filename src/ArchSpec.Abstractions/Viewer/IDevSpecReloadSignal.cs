namespace ArchSpec.Abstractions.Viewer;

/// <summary>Dev hot-reload notifications when a local `.as` spec changes.</summary>
public interface IDevSpecReloadSignal
{
    event Action? Changed;

    void Notify();
}
