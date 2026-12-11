using ArchSpec.Host.Configuration;
using ArchSpec.Host.Security;

namespace ArchSpec.Host.Services.Abstractions;

public interface IHostBootstrap
{
    ArchSpecTomlRoot Load(IHostEnvironment environment);

    ArchSpecAccessOptions LoadAccessOptions(IHostEnvironment environment);
}
