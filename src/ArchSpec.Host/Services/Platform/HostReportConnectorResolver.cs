using ArchSpec.Abstractions.Connectors;
using ArchSpec.Execution.Runtime.Platform;
using ArchSpec.Host.Services.Connectors;
using ArchSpec.Host.Services.Telemetry;

namespace ArchSpec.Host.Services.Platform;

public sealed class HostReportConnectorResolver(
    RuntimeConnectorResolver inner,
    HostTelemetryStore telemetryStore) : IReportConnectorResolver
{
    public IDataSourceConnector Resolve(string runtimeConfigPath, string? connectorId)
    {
        var connector = inner.Resolve(runtimeConfigPath, connectorId);
        if (string.Equals(connector.Id, "witdb", StringComparison.OrdinalIgnoreCase)
            || connector is TelemetryRecordingConnector)
        {
            return connector;
        }

        return new TelemetryRecordingConnector(connector, telemetryStore);
    }
}
