---
type: ADR
id: ARCHSPEC-ADR-0001
title: "Коннекторы как plugins"
status: "Accepted"
date: 2026-06-24
tags: [archspec, adr]
language: ru
relates:
  - FORGE-ADR-0014
  - ARCHSPEC-ADR-0082
---

# ARCHSPEC-ADR-0001: Коннекторы как plugins

## Context

v0.1: SQL Server был зашит в `ArchSpec.Data`. Нужны другие источники (Postgres, mock, Parquet) без раздувания host.

**Фильтры** остаются в **Core + `.archspec`** — это не зона коннектора (см. [docs/FILTERS_RU.md](../docs/FILTERS_RU.md)).

## Decision

### Слои

| Слой | Ответственность |
|------|-----------------|
| **ArchSpec.Abstractions** | `IConnectorPlugin`, `IDataSourceConnector`, `CompiledQuery`, `ConnectorRegistry` |
| **ArchSpec.Core** | parser, `FilterDefinition`, `QueryCompiler`, chart/table payloads |
| **ArchSpec.Connector.*** | dll в `connectors/` |
| **ArchSpec.Host** | plugin loader, Blazor UI фильтров, orchestration |

### Контракт

```csharp
public interface IConnectorPlugin
{
    string Id { get; }
    void ConfigureServices(IServiceCollection services, IConfiguration configuration);
}

public interface IDataSourceConnector
{
    string Id { get; }
    Task<…> QueryAsync(CompiledQuery query, …);
    Task<…> QueryDistinctStringsAsync(string sql, …);
}
```

Manifest: TOML из **`@runtime`** в `.archspec` (alias `@config` deprecated) — секции `[providers.*]`, `[plugins]`, `[[plugins.load]]` (`is_provider = true` на data-plugin entries).

Host bootstrap: `src/ArchSpec.Host/dash-spec.toml` — **только** `[dashboard] spec_path` (где лежит `.archspec`).

### Dashboard → connector

```text
@runtime "demo.toml"

@dashboard demo_soak
dashboard "…" {
  connector sqlserver
  …
}
```

- **`@runtime`** — **обязателен**. Путь к TOML manifest **относительно `.archspec`**. Без `@runtime` host не стартует. (`@config` — deprecated alias, см. [ADR-0019](ARCHSPEC-ADR-0019-runtime-directive.md).)
- **`connector sqlserver`** — id плагина из `[plugins]` в том же TOML.

Пример `samples/demo/demo.toml`: `connection_string`, `plugins`, `[[plugins.load]]`.

Секреты: правка TOML локально, `dash-spec.local.toml` в `.gitignore` как отдельный `@runtime`, или env `Connectors__SqlServer__ConnectionString`.

## Non-goals v0.2

- Hot reload plugins
- Connector-specific filter types
- Forge host plugin (отдельный ADR)

## Consequences

- Новый backend = новая dll в `connectors/`, строка в manifest
- Фильтры не дублируются в connector config
- Demo sample: `samples/demo/demo.toml` через `@runtime` в `demo-soak.archspec`
