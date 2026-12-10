---
type: ADR
id: ARCHSPEC-ADR-0096
title: "Placement flow (filter surfaces)"
status: "Accepted"
date: 2026-10-07
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0093
  - ARCHSPEC-ADR-0095
---

# ARCHSPEC-ADR-0096: Placement flow (filter surfaces)

## Decision

- **`placement flow`** — dedicated qualified block for **where filter widgets appear** (Studio layer separate from `wire` / `data`).
- Short anchors: `report`, `page.<id>`, `card.<id>` (not `chrome.*`).
- **`show flow`** — legacy chrome/toolbar syntax and non-placement routes; new specs use `placement` for filters.
- Lowering: same runtime fields as toolbar routes (`DashboardFilters`, `LocalFilters`, page toolbar board).

## Example

```text
placement flow
  usage_date -> report
  app_name -> card.events_detail
end placement flow
```

## Pipeline

`DocumentCompilePipeline.ScopeFlows`: **data → placement → route (show/wire/action)**; document phases in [ADR-0097](ARCHSPEC-ADR-0097-document-compile-pipeline.md).
