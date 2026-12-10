# ArchSpec.Presentation

Shared Blazor Razor Class Library for **ArchSpec.Host** (web viewer) and **ArchSpec Studio** (Report Preview).

## Status

Phase **II3** scaffold ([ARCHSPEC-ADR-0047](../design/ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md) §6, [ARCHSPEC-ADR-0051](../design/ARCHSPEC-ADR-0051-language-affinity-modeling-execution.md) §4b).

| Milestone | Scope |
|-----------|-------|
| **Now** | RCL shell + `RichTextView` (Creole-subset, [ADR-0005](../../design/ARCHSPEC-ADR-0005-rich-text-creole-subset.md)) |
| **Next** | Extract chart/card/filter components from Host |
| **Gate** | Studio v0 references this package — not `ArchSpec.Host` |

## Consumers

- `ArchSpec.Host` — consumption viewer shell (thin)
- `dash-spec-studio` — desktop authoring + Report Preview (Phase III1)

Session parity (same spec → same payload hash) is enforced via `IReportPreviewSession` in `ArchSpec.Abstractions` and Execution.Runtime session extract — not WebView2 embed of Host URL.

See [ARCHSPEC-II3-presentation-scaffold.md](../design/ARCHSPEC-II3-presentation-scaffold.md).
