---
type: ADR
id: ARCHSPEC-ADR-0059
title: "Vertical viz render plugins"
status: "Accepted"
date: 2026-09-28
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0008
  - ARCHSPEC-ADR-0013
  - ARCHSPEC-ADR-0033
---

# ARCHSPEC-ADR-0059: Vertical viz render plugins

## Context

Built-in diagram renderers (Chart.js, matrix-canvas, table, …) lived inside `ArchSpec.Host`: Razor components, static JS/CSS, and matrix toolbar toggles in `DashboardCardView`. That broke the microkernel model from ADR-0033 and made heatmap fixes fragile (host “knew” matrix UX).

## Decision

1. **`ArchSpec.Viz`** — host↔plugin contract: `CardRenderResult`, `CardVizRenderContext`, `CardActionRequest`, DOM id helpers, chart height helper, `IOnClickInteractionService`.
2. **`plugins/viz/ArchSpec.Plugin.Viz.Builtins`** — Razor class library; one **`IArchSpecPlugin` per `render` id** (`viz_matrix_canvas`, `viz_chartjs`, …). Each plugin registers:
   - `IVizPlugin` backend (data-family fallback),
   - `VizRendererDescriptor`,
   - card viz `IComponent` via `RegisterCardVizComponent`,
   - optional card toolbar via `RegisterVizCardToolbar` (viz display toggles; see ADR-0062).
3. **Host** — `CardVisualization` remains the slot; `DynamicComponent` + registries built from contributor registry after plugin load. Card chrome toolbar dispatches viz-owned toolbar components. Static assets served from `_content/ArchSpec.Plugin.Viz.Builtins/`.
4. **Execution unchanged** — payloads still built in `ArchSpec.Execution.Runtime`; only presentation moves to plugins.

## Consequences

- New renderer: add vertical slice under `plugins/viz/` (or product DLL later with `[[viz.load]]`), register contributors; no Host `switch`.
- Matrix UX (values / X labels) ships with matrix render plugins, not host card view.
- **Next:** optional `[[viz.load]]` DLL staging for product-only renderers (same pattern as extension plugins).
- **Quality:** `node --check` on `wwwroot/js/*.js` at build; Playwright E2E (`tests/ArchSpec.Host.E2E`) fails on `console.error`, `pageerror`, and failed script loads — see [docs/E2E.md](../docs/E2E.md).
