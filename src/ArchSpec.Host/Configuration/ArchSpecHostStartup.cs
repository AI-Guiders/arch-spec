using System.Globalization;
using ArchSpec.Execution.Parsing;
using ArchSpec.Host.Services.Abstractions;
using ArchSpec.Host.Security;

namespace ArchSpec.Host.Configuration;

/// <summary>Cold-start planet context shared across Host DI (ADR-0099 B3.4).</summary>
public sealed class ArchSpecHostStartup
{
    public required ArchSpecTomlRoot Bootstrap { get; init; }

    public required HostShellBootstrap HostShell { get; init; }

    public required CatalogBootstrap Catalog { get; init; }

    public required CatalogSourceState CatalogState { get; init; }

    public required string DefaultSpecPath { get; init; }

    public required string StartupConfigPath { get; init; }

    public required string StartupRuntimeReference { get; init; }

    public required string DefaultSpecRelativePath { get; init; }

    public required string DefaultSpecDirectory { get; init; }

    public required CultureInfo UiCulture { get; init; }

    public required TimeZoneInfo DisplayTimeZone { get; init; }

    public required ArchSpecAccessOptions AccessOptions { get; init; }

    public required string HostDatabasePath { get; init; }

    public required IHostDatabaseInitializer HostDatabase { get; init; }
}
