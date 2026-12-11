using System.Globalization;
using ArchSpec.Host.Security;

namespace ArchSpec.Host.Configuration;

public sealed class ArchSpecHostStartup
{
    public required ArchSpecTomlRoot Bootstrap { get; init; }

    public required string DefaultSpecDirectory { get; init; }

    public required CultureInfo UiCulture { get; init; }

    public required ArchSpecAccessOptions AccessOptions { get; init; }
}
