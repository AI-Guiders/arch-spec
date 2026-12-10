---
type: ADR
id: ARCHSPEC-ADR-0019
title: "`@runtime` — manifest вне DSL"
status: "Accepted"
date: 2026-07-02
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0017
  - ARCHSPEC-ADR-0024
---

# ARCHSPEC-ADR-0019: `@runtime` — manifest вне DSL

## Context

Преамбула `.archspec` смешивала **язык отчёта** (dashboard, cards, `include diagram`) и **deployment** (connection string, plugin DLL). Директива `@config` звучала как часть DSL, хотя это runtime manifest в TOML.

PlantUML-подобный authoring: `.archspec` + файловые include — без TOML presets. Остаётся один внешний файл для Host: connectors/plugins.

## Decision

### `@runtime` → `runtime { manifest = … }`

```text
runtime {
  manifest = "demo.toml"
}
```

| Ключ | Назначение |
|------|------------|
| `manifest` | **обязателен** в `runtime { }` — путь к TOML (относительно `.archspec`): `[providers.*]`, `[plugins]`, `[[plugins.load]]` |

Surface `@runtime "…"` и `@config "…"` **удалены** — [ADR-0024](ARCHSPEC-ADR-0024-document-authoring-layers.md).

Содержимое manifest **не** ArchSpec DSL — только infra. Секреты: `*.local.toml`, env `Connectors__*`.

### Host bootstrap (без изменений по смыслу)

`dash-spec.toml` у Host — только `[dashboard] spec_path` (или `ARCHSPEC_SPEC_PATH`). Не смешивать с `@runtime` продукта.

### Demo sample

`samples/demo/` — без `@diagramlibrary`: `diagrams/`, `presentations/`, `palettes/`, явные `datasource`/`bind` на card ([ADR-0017](ARCHSPEC-ADR-0017-file-includes-and-stdlib.md)).

## Non-goals v0.6

- Замена TOML manifest на JSON/YAML/env-only (отдельный инкремент)
- Hot reload `@runtime` / смена manifest без рестарта Host

## Consequences

- Core: `ReadRuntimePath`, `ConsumedRuntimePath`; `@config` → alias
- demo + demo: `@runtime "…local.toml"`
- Tomlyn в Host — только bootstrap + runtime manifest; `SpecLibrary` TOML — deprecated path для старых spec
