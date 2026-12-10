# ArchSpec SDK (plugin authors)

Normative boundary: [ARCHSPEC-ADR-0082](../../design/ARCHSPEC-ADR-0082-archspec-sdk.md).

## What you build

| Plugin kind | Interface (in `ArchSpec.Abstractions`) | Deploy folder |
|-------------|----------------------------------------|---------------|
| Data source | `IConnectorPlugin`, `IDataSourceConnector` | `connectors/` |
| Dataflow transform | `ITransformPlugin`, `IDataFlowTransform` (ADR-0080) | `transforms/` |
| Semantic type | `ITypePlugin`, `IValueType` (ADR-0081) | `transforms/` or `plugins/` |
| Host extension (card/viz) | `IArchSpecPlugin`, … | `plugins/` |

## What you must not reference

`ArchSpec.Core`, `ArchSpec.Modeling.*`, `ArchSpec.Execution.*`, `ArchSpec.Host` — internal; will break without semver notice.

## Package (phased)

```xml
<PackageReference Include="ArchSpec.Abstractions" Version="0.2.*" />
```

Meta package `ArchSpec.Sdk` will aggregate Abstractions + templates when S1/S2 in ADR-0082 ship.

## Manifest

Same runtime TOML as dashboards — `[[plugins.load]]` with `id` + `path` ([ADR-0001](../../design/ARCHSPEC-ADR-0001-connectors-as-plugins.md)).

## Monorepo samples

- `connectors/ArchSpec.Connector.SqlServer`
- `connectors/ArchSpec.Connector.Postgres`

Copy output dll beside Host or point `path` in manifest.

## Stdlib first

Most dashboards use builtin connector/transform/type ids only. Custom dll is for the ~5% case ([ADR-0081 personas](../../design/ARCHSPEC-ADR-0081-type-plugins.md)).
