---
type: ADR
id: ARCHSPEC-ADR-0099-B3
title: "viewer migration checklist (Host -> Surface.Blazor)"
status: "Accepted"
date: unknown
tags: [archspec, adr]
language: en
relates:
  - ARCHSPEC-ADR-0099
---

# ARCHSPEC-ADR-0099-B3: viewer migration checklist (Host -> Surface.Blazor)

## Current state (`develop` after B3.6)

- `ArchSpec.Surface.Blazor` — **viewer surface** (dashboard `.razor`, `Commands/*`, session/presentation/rendering, `MainLayout` + interactive pages).
- **Host shell** — `App.razor`, `Routes.razor`, `Admin.razor`; `AddArchSpecHostAsync` / `UseArchSpecHost`; planet bootstrap, adapters, endpoints.
- **UI RCL** — `ArchSpec.Presentation` (filter chrome); viewer UI root is Surface, not Host.
- **Viewer plugins** — `ArchSpec.Viewer`; Host loaders + planet builtins only.
- **Planet** — bootstrap, DB, git/catalog, connectors, EF — `ArchSpec.Host` (no Presentation ref).

Goal **B3 canon**: viewer surface testable and packaged without treating Host as the UI root.

## Blocker discovered (2026-10-07)

A naive `git mv` of Components + Commands + Presentation into Surface breaks **`Surface → must not → Host`** because viewer code directly references:

- `ArchSpec.Host.Plugins` / `Builtins`
- `ArchSpec.Host.Services.Dev`, `Diagnostics`, `Settings`, `Git`
- `ArchSpecHostContext`, `ArchSpecParseOptionsProvider`

**Order matters:** extract plugin/catalog **ports** before moving `.razor` trees.

## Checklist (all required for B3 «без partial»)

| Step | Deliverable | Proof |
|------|-------------|--------|
| **B3.1** | `ICardRenderer`, `IDashboardSession` in `ArchSpec.Viz.Platform` (extend `IReportSession`); loader via `IReportSpecBootstrap` / `ReportBootstrapResult`; `CatalogBootstrap` / `CatalogSourceState` in `ArchSpec.Core.Catalog`; `IHostPathResolver`, `IViewerRuntimeContext` in `ArchSpec.Abstractions.Hosting` | **Done** (`develop`): Host aliases + `ViewerRuntimeContextAdapter`; build + Host.Tests + Arch + L3 |
| **B3.2** | `ArchSpec.Viewer` + `ArchSpec.Viewer.Plugins` (registries, bootstrap, builtins); `IViewerPluginHost` in `Abstractions.Viewer`; Host keeps loaders + planet builtins (`Diagnostics`, `OnClickInteractionService`) | **Done** (`develop`): Arch `Viewer_must_not_reference_Host` + `Surface_Blazor_must_not_reference_Host`; Surface refs Viewer |
| **B3.3** | `ArchSpec.Surface.Blazor` → `Sdk.Razor`; move `Components/`, `Commands/`, `Services/Presentation`, `Services/Rendering`, `DashboardSessionService` | **Done** (`develop`): Host keeps `App`/`Routes`/`Admin` |
| **B3.4** | Host `Program`: `AddArchSpecBlazorViewerShell` + `AddArchSpecBlazorViewerSession` + `AddArchSpecHostViewerPlatform` (adapters only) + deploy services | **Done**: `AddArchSpecHostAsync` + `UseArchSpecHost` |
| **B3.5** | Arch: `Host_must_not_reference_Presentation`; existing `Surface_Blazor_must_not_reference_Host` | **Done** (local): Host dropped `ArchSpec.Presentation` ref; `FilterLargeListOptions` SSOT in Core |
| **B3.6** | Smoke: `ArchSpec.Host.E2E` (Playwright `/` + demo soak) | **Done**: 5/5 E2E; `ViewerHostSmokeTests` + `JavaScriptSmokeTests` green |

## Non-goals

- acme / planet specs (forge soak only).
- `ArchSpec.Surface.Bff` (ADR-0086 S2).

## Definition of done (goal close)

All checklist rows **B3.1–B3.6** green; ADR-0099 header B3 line updated to **Implemented** (not partial).
