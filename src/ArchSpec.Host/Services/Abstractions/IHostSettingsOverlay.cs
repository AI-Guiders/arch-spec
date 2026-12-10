using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Abstractions;

public interface IHostSettingsOverlay
{
    void Apply(ArchSpecTomlRoot bootstrap);
}
