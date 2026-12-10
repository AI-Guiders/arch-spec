---
type: ADR
id: ARCHSPEC-ADR-0099
title: "Surface.Blazor — full separation and contract testing"
status: "Accepted"
date: 2026-10-07
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0047
  - ARCHSPEC-ADR-0086
  - ARCHSPEC-ADR-0098
  - ARCHSPEC-ADR-0048
---

# ARCHSPEC-ADR-0099: Surface.Blazor — full separation and contract testing

## Context

[ADR-0086](ARCHSPEC-ADR-0086-surfaces-as-plugins-bff.md) phases **S0–S3** describe surfaces as plugins. Today **`ArchSpec.Host`** still owns:

- Report **session** (`DashboardSessionService`, `IDashboardSession`)
- Spec **load/compile** (`DashboardSpecLoader` → `IReportSpecBootstrap` / `IReportCompiler` + `SpecLibraryComposer`)
- **Render** orchestration (`CardRenderService`)
- Blazor **UI** (`ArchSpec.Presentation`, pages, circuit)

Contracts (`IDashboardSession`, `IDashboardSpecLoader`) live under `ArchSpec.Host.Services.Abstractions` and reference Host types (`LoadedDashboard`, `SpecLoadOptions`). That blocks:

- Testing **platform behavior** without ASP.NET / Blazor / EF
- Swapping **Surface.Bff** or **Studio** without copying Host internals
- Planet repos (products on ArchSpec) depending on a **stable compile + session API**, not on Host layout

[ADR-0098](ARCHSPEC-ADR-0098-compiler-import-namespaces.md) adds a **compiler front** (`ArchSpecCompiler`, `archspec.toml` index). That belongs to **Platform**, not to a Blazor deployable.

**Decision:** **fully separate** Platform session/compile from **Surface.Blazor**; validate Platform through **contract tests** that do not reference any surface assembly.

## Decision

### 1. Three layers (normative)

```text
┌─ ArchSpec.Platform.* ─────────────────────────────────────────────┐
│  Modeling.Parse (F#) — ArchSpecCompiler, import index, diagnostics │
│  Execution.Compilation — library compose, resolve                    │
│  Execution.Runtime — ReportSession (impl), spec bootstrap, refresh │
│  Abstractions — IReportSession, IReportCompiler, wire DTOs (evolve) │
└────────────────────────────┬──────────────────────────────────────┘
                             │ in-proc only; no ASP.NET
┌─ ArchSpec.Surface.Blazor ─┴───────────────────────────────────────┐
│  ASP.NET host, SignalR circuit, DI glue, catalog/git ops (viewer)   │
│  References: Platform + Presentation RCL + Viz plugins            │
└────────────────────────────┬──────────────────────────────────────┘
                             │ optional later
┌─ ArchSpec.Surface.Bff ───┴──────────────────────────────────────┐
│  HTTP/OpenAPI over same IReportSession (ADR-0086 S2)                │
└─────────────────────────────────────────────────────────────────────┘
```

**Rule:** `ArchSpec.Platform.*` projects **must not** reference `Microsoft.AspNetCore.*`, `ArchSpec.Presentation`, or `ArchSpec.Host`.

**Rule:** `ArchSpec.Surface.Blazor` **must not** call `ArchSpecParser.Parse` directly; it uses **`IReportCompiler`** / session load APIs from Platform.

### 2. Contract surface (Abstractions)

Move and rename (incremental; old names deprecated):

| Today (Host) | Target (Abstractions) |
|--------------|------------------------|
| `IDashboardSession` | `IReportSession` |
| `IDashboardSpecLoader` | `IReportBootstrap` or method on `IReportCompiler` |
| `LoadedDashboard` | `ReportBootstrapResult` (no Host namespace) |
| `CardRenderResult` | move to Abstractions.Session or Abstractions.Render |

Session responsibilities **unchanged** semantically: load catalog/spec, filter state, connector resolution, card render **payload** production (not Blazor markup).

**Compile** responsibilities:

| API | Owner |
|-----|--------|
| `ArchSpecCompiler.compile` (F#) | Modeling.Parse — C# adapter `IReportCompiler` in Execution.Compilation |
| `archspec.toml` project index | Modeling.Parse.Project — consumed by compile only |

### 3. Package map (target sln)

| Package | Role |
|---------|------|
| `ArchSpec.Modeling.Parse` | F# compiler pipeline (0098) |
| `ArchSpec.Execution.Compilation` | C# bridge, `SpecLibraryComposer`, `IReportCompiler` |
| `ArchSpec.Execution.Runtime` | `ReportSession` implementation (extract from Host) |
| `ArchSpec.Abstractions` | `IReportSession`, bootstrap/render ports, payload DTOs |
| `ArchSpec.Surface.Blazor` | **New** — current `ArchSpec.Host` viewer + `Program.cs` |
| `ArchSpec.Host` | **Alias deploy** — thin meta-package or renamed entry (transition: Host → Surface.Blazor) |
| `ArchSpec.Presentation` | Blazor RCL only; referenced by Surface.Blazor |

### 4. Contract testing (why full separation)

Test layers **do not** require Blazor, browser, or planet SQL:

| Layer | Project (direction) | Proves |
|-------|---------------------|--------|
| **L1 — Language** | `ArchSpec.Modeling.Parse.Tests` | Parse, import header, index, `compileReportModule` |
| **L2 — Compile** | `ArchSpec.Execution.Compilation.Tests` | `IReportCompiler` on `samples/demo`, golden document id / wiring graph |
| **L3 — Session** | `ArchSpec.Platform.Session.Tests` (new) | `IReportSession` with **fake connector** + in-memory spec text; filter mutate; render payload hash |
| **L4 — Surface** | `ArchSpec.Surface.Blazor.Tests` / E2E | DI wiring, one smoke page (optional) |

**L3 is the independence goal:** Platform session tested against **fakes** implementing `IDataSourceConnector`; no `WebApplicationFactory` unless testing Surface.

Contract tests may use:

- `tests/Fixtures/import-project/` (Demo.*, ADR-0098)
- `samples/demo/` (`import` + `archspec.toml` index; `disable_legacy_includes`)

Planet specs (**product namespaces** in their own repos) are **out of dash-spec** CI; planets run their own contract suite against published Platform packages.

### 5. Phased delivery (this ADR)

| Phase | Deliverable | Proof |
|-------|-------------|-------|
| **B0** | This ADR + analyzer rule: Platform → no AspNetCore | Build graph |
| **B1** | `IReportSession` + types in `Abstractions`; Host implements via type forward / adapter | Host tests green |
| **B2** | `ReportSession` + `ReportSpecBootstrap` in `Execution.Runtime`; Host deletes duplicate logic | L3 session tests |
| **B3** | `ArchSpec.Surface.Blazor` project; Host references it or rename | Same E2E |
| **B4** | `IReportCompiler` wraps F# `ArchSpecCompiler`; loader uses index | **Done** — L2 `Execution.Compilation.Tests` (`samples/demo`, `Fixtures/import-project`) |
| **B5** | Product migration: `archspec.toml` + `import` (product repo only) | product soak parse in planet CI |

**Order vs 0098:** B4 can overlap B2; **planet migration (B5) after B2** so a product does not depend on Host internals.

### 6. What stays on Surface.Blazor only

- Catalog webhook, WitDB control center ([0042](ARCHSPEC-ADR-0042-host-control-center-witdb.md))
- Command plane slash UI ([0043](ARCHSPEC-ADR-0043-filter-command-palette.md))
- File watchers for dev reload (may call `IReportCompiler` reload hook)
- Windows service hosting, Kestrel, static files

### 7. Non-goals (B0–B3)

- Surface.Bff HTTP (0086 S2)
- Studio desktop
- Mandating Blazor for partners
- Moving viz plugins out of Surface deploy (still bundled with Blazor reference surface)

## Consequences

- **Product language:** «Platform + Surface.Blazor deploy»; compile/import docs point to Platform API.
- **Products / planets:** integrate via **NuGet/platform refs** + own `archspec.toml`; no external-specific examples in `dash-spec` samples (Demo.* only).
- **Regression safety:** L3 contract suite runs on every PR without browser.

## Summary

- **Fully separate** Platform (compile + session) from **Surface.Blazor** (ASP.NET viewer).
- **Test Platform by contracts** (L1–L3) without Host or Blazor.
- **Product `import` migration** follows Platform extraction (B5), not the other way around.
