# ARCHSPEC-II3: Presentation package scaffold

| | |
|---|---|
| **Status** | Active |
| **Date** | 2026-09-14 |
| **Phase** | II3 ([ADR-0051](ARCHSPEC-ADR-0051-language-affinity-modeling-execution.md) §4b) |
| **Relates to** | [ADR-0047](ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md) §6 · [STUDIO-WAVE-A-CDP-HANDOFF](https://github.com/AI-Guiders/dash-spec-studio/blob/main/design/STUDIO-WAVE-A-CDP-HANDOFF.md) Track B |

## Goal

Create `ArchSpec.Presentation` as the shared UI home for Host + Studio before component extract. Studio must not reference `ArchSpec.Host`.

## Shipped (this slice)

| Artifact | Role |
|----------|------|
| `src/ArchSpec.Presentation/` | net10.0 Razor Class Library shell (`PresentationPlaceholder.razor`) |
| `ArchSpec.slnx` | project wired |
| `IReportPreviewSession` | Abstractions port stub for Report Preview + parity fingerprint |
| Package README | consumer map + ADR pointers |
| `RichTextView.razor` | Creole-subset inline markup ([ADR-0005](ARCHSPEC-ADR-0005-rich-text-creole-subset.md)); extracted from Host |
| `ArchSpec.Host` → `ArchSpec.Presentation` | `ProjectReference`; card titles + heatmap/matrix axis/legend labels use shared component |

## Deferred (follow-up slices)

| Item | Why deferred |
|------|--------------|
| `IReportSession` full port | `IDashboardSession` still Host-local; move with Execution.Runtime session extract (II1) |
| Chart/card/filter extract | Requires Host slimming + Studio v0 wiring (Phase III) |
| Studio project reference | Track A (gdlc/deck) merges before Presentation refs |
| WebView2 → Host URL | Explicit anti-pattern per ADR-0047 |

## Dependency rule

```text
ArchSpec.Presentation  →  ArchSpec.Abstractions, ArchSpec.Execution.Runtime (CreoleSubset)
ArchSpec.Host            →  ArchSpec.Presentation
dash-spec-studio         →  ArchSpec.Presentation + Execution.* (Phase III1)
```

Presentation does **not** reference Host.

## Acceptance gate (Phase III1)

- Studio Report Preview renders via shared Presentation + Execution session
- Session parity test: same `.archspec` → same `GetPayloadFingerprintAsync()` in Host and Studio
