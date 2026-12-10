---
type: ADR
id: ARCHSPEC-ADR-0052
title: "Catalog emit drift gate (W0)"
status: "Accepted"
date: 2026-09-13
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0051
---

# ARCHSPEC-ADR-0052: Catalog emit drift gate (W0)

## Context

Phase I1 requires `dash.catalog.gdl` → `DashCatalog.g.cs` emit with MSBuild regen. Without a CI gate, hand-edits or stale commits drift from `gdlc emit` output (AP-02 anti-pattern in ADR-0051).

Wave 2.5 wiring (`authoring/archspec.gdlproj`, `Platform.Gdl.Emit`) landed in Host; this ADR records the **drift gate** only — not Planet Split Modeling (W3+) and not elimination of `DashboardCatalog.Load()` dual path (W1).

## Decision

1. **SSOT:** `src/ArchSpec.Host/Catalog/dash.catalog.gdl` via `authoring/archspec.gdlproj`.
2. **Generated artifact:** `src/ArchSpec.Host/Generated/DashCatalog.g.cs` — committed, regen via MSBuild `BeforeCompile` or CLI.
3. **Drift gate:** MSBuild target `GdlEmitVerify` (from `authoring-toolchain/build/Platform.Gdl.Emit.targets`) re-emits to `obj/.../gdl-emit-verify` and fails on byte mismatch.
4. **CI:** `ArchSpec.GdlEmit.Tests/DashCatalogEmitDriftTests` builds `gdlc` then runs `dotnet msbuild -t:GdlEmitVerify` on `ArchSpec.Host.csproj` (no Host C# compile required).

## Local workflow

```powershell
# Regen (when dash.catalog.gdl changes)
dotnet build src/ArchSpec.Host/ArchSpec.Host.csproj -c Release -p:GdlEmitForce=true

# Drift check (same as CI gate)
dotnet msbuild src/ArchSpec.Host/ArchSpec.Host.csproj -p:Configuration=Release -t:GdlEmitVerify

# Or via test suite
dotnet test tests/ArchSpec.GdlEmit.Tests/ArchSpec.GdlEmit.Tests.csproj -c Release --filter DashCatalogEmitDrift
```

**Prerequisite:** sibling checkout `../authoring-toolchain` (Host imports `Platform.Gdl.Emit.props` when present).

## Non-goals (this leaf)

- Remove `DashboardCatalog.Load()` runtime-parse path (W1).
- `ArchSpec.Modeling.*` scaffold or grammar port (W3+).
- Deck / planet gdlproj expansion beyond catalog.

## Consequences

- PRs that edit `dash.catalog.gdl` without regen fail CI.
- Reviewers reject hand-maintained constants parallel to GDL emit (ADR-0051 anti-pattern).
