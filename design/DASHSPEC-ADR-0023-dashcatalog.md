---
type: ADR
id: ARCHSPEC-ADR-0023
title: "`.dashcatalog` and report catalog"
status: "Accepted"
date: 2026-07-02
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0011
  - ARCHSPEC-ADR-0017
  - ARCHSPEC-ADR-0019
  - ARCHSPEC-ADR-0024
---

# ARCHSPEC-ADR-0023: `.dashcatalog` and report catalog

## Context

Host загружает `.dashcatalog` — whitelist отчётов для зрителя: автор добавляет `.archspec` + entry в git.

Табы внутри soak — подразделы одного отчёта; catalog — **верхний** уровень (разные entry → разные `.archspec`).

## Decision

### Файл `.dashcatalog`

```text
@catalog demo

default = soak

entry soak as "Demo — Dev Soak"
  archspec "demo-soak.archspec"

entry stakeholder as "Сводка"
  archspec "demo-stakeholder.archspec"
```

| Элемент | Правило |
|---------|---------|
| `@catalog <id>` | корень файла; **без** outer `{ }` и inner `catalog { }` ([ADR-0024](ARCHSPEC-ADR-0024-document-authoring-layers.md)) |
| `default = <entry_id>` | опционально; иначе первая `entry` |
| `entry <id> as "Title"` | `archspec "path"` — относительно каталога catalog |
| target | `@dashboard` или standalone `@tab` module |

Title entry (`title = "…"` in entry block) — display в catalog picker; для `@tab` target может дублировать / заменять optional title на `report` ([ADR-0024](ARCHSPEC-ADR-0024-document-authoring-layers.md)). Display vocabulary: [ADR-0031](ARCHSPEC-ADR-0031-display-vocabulary-no-as.md) (`title` / `label`, без `as`).

### Host bootstrap

```toml
[host]
dashhost = "archspec/planet.dashhost"
```

```text
# planet.dashhost
catalog "catalogs/demo.dashcatalog"
```

Catalog path — только из `.dashhost` ([ADR-0054](ARCHSPEC-ADR-0054-dashhost-module.md)); `spec_path` удалён.

### UI

Если catalog загружен и entries > 1 — dropdown «Отчёт» в header. Переключение перезагружает выбранный `.archspec` (тот же `runtime.manifest`, если совпадает).

### Безопасность

Catalog — whitelist: только перечисленные пути. Upload в prod не даёт новых entry.

## Non-goals

- TOML `[[dashboard.catalog]]` (ops override — follow-up)
- Права на entry per-user
- Вложенные catalog

## Consequences

- demo: `catalogs/demo.dashcatalog` — flat `@catalog id` + entries
- Core: `CatalogParser` — flat body only ([ADR-0024](ARCHSPEC-ADR-0024-document-authoring-layers.md))
- Host: picker, session `LoadCatalogEntryAsync`, watcher `.dashcatalog`

## Amendment (ADR-0030, proposed)

Optional **`group <id> { title = "…"; entry { … } }`** в том же `.dashcatalog` — секции picker UI. Entry: `entry <id> { title = "…"; archspec = "…" }`. См. [ADR-0030](ARCHSPEC-ADR-0030-report-scale-pages-gates-and-suites.md), [ADR-0031](ARCHSPEC-ADR-0031-display-vocabulary-no-as.md). Ungrouped entries — backward compat.
