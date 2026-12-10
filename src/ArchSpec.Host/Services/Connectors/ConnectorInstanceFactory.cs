using ArchSpec.Abstractions.Connectors;
using ArchSpec.Connector.WitDb;
using ArchSpec.Host.Configuration;
using Microsoft.Extensions.Options;

namespace ArchSpec.Host.Services.Connectors;

/// <summary>Constructs connector instances for per-entry runtime TOML bindings.</summary>
internal static class ConnectorInstanceFactory
{
    public static IDataSourceConnector Create(string providerId, ProviderTomlSection section) =>
        providerId.ToLowerInvariant() switch
        {
            "witdb" => new WitDbConnector(Options.Create(new WitDbConnectorOptions
            {
                ConnectionString = section.ConnectionString,
                CommandTimeoutSeconds = section.CommandTimeoutSeconds,
                MaxRows = section.MaxRows,
            })),
            _ => throw new InvalidOperationException(
                $"Per-entry runtime binding does not recognize provider '{providerId}'."),
        };
}
