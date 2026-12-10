---
type: ADR
id: ARCHSPEC-ADR-0048
title: "Modeling vs Execution — planet DSL split (F# parse)"
status: "Accepted"
date: 2026-09-02
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0017
  - ARCHSPEC-ADR-0024
  - ARCHSPEC-ADR-0036
  - ARCHSPEC-ADR-0047
  - ARCHSPEC-ADR-0051
---

# ARCHSPEC-ADR-0048: Modeling vs Execution — planet DSL split (F# parse)

## Context

`ArchSpec.Core` today mixes **declare-time** and **runtime** concerns in one C# assembly:

| Area | Today (`ArchSpec.Core`) | ~scale |
|------|-------------------------|--------|
| Lexer + parsers (`Parsing/*`) | hand-rolled recursive descent, `TryKeyword` chains | ~56 files · ~8.5k LOC |
| IR (`Model/*`) | records (`DashboardDocument`, `CardDefinition`, …) | ~22 files |
| Resolve / effective model | `Resolution/`, `Parsing/IncludeExpander`, `SpecResolver` | mixed with parse |
| Runtime bind / payloads | `Runtime/`, `Compilation/QueryCompiler` | C# — correct layer |
| Project / imports | `Authoring/ArchSpecProject` → federation `Authoring.Core` | thin C# shim |

Problems:

- **Parser sprawl** — `CardParser` and peers are large hand-rolled `TryKeyword` ladders with mutable parse state; hard to extend and test in isolation.
- **No algebraic IR boundary** — optional card children are nullable fields + runtime throws; new keywords need manual ladder updates across many files.
- **Diagnostics** — `ArchSpecParseException` throw-on-error; federation Authoring uses accumulated `AuthoringDiagnostic` lists.
- **Layer blur** — [ADR-0047](ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md) names Platform vs Surfaces; **inside** platform, parse/IR still shares a package with session builders and SQL compile.

Federation split ([GUIDERS-FSHARP-ADR-0002](https://github.com/AI-Guiders/guiders-fsharp/blob/main/docs/adr/GUIDERS-FSHARP-ADR-0002-model-guild-fsharp-ownership.md)):

```text
Platform.Modeling.*     F#   parse, IR SSOT, validation, conformance
Platform.Execution.*    C#   mechanics, UI, session, emit — consumers only
```

ArchSpec owns `.archspec` / `.dashdiagram` / … grammar in-repo ([GUIDERS-ADR-0048](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/adr/GUIDERS-ADR-0048-authoring-quarry-family.md) §Planet boundary — federation does not own archspec bodies). This ADR applies the **Modeling / Execution** seam inside dash-spec only. GDL federation promotion, file renames, and public authoring narrative are **out of scope** until Studio ships.

## Decision

### 1. Planet package prefix (normative)

```text
ArchSpec.Modeling.*     F#   grammar, AST SSOT, parse, validation, conformance vectors
ArchSpec.Execution.*    C#   resolve, bind, session, query compile, runtime payloads, connectors
```

**Dependency rule:** `ArchSpec.Execution.*` → `ArchSpec.Modeling.*`. Never a second authoritative AST in Execution.

Surfaces ([ADR-0047](ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md)) and `ArchSpec.Host` remain **Execution consumers** — they do not own grammar.

```text
dash-spec repo (planet platform)
├── src/ArchSpec.Modeling.Core          F#  IR spine, diagnostics, source spans
├── src/ArchSpec.Modeling.Parse         F#  lexer, token reader, block syntax, parsers (ADR-0017 roots)
├── src/ArchSpec.Execution.Core         C#  resolve, effective model, workspace index
├── src/ArchSpec.Execution.Runtime      C#  bind, QueryCompiler, MatrixPayloadBuilder, …
├── src/ArchSpec.Execution.Catalog      C#  dashcatalog, git sync (when split from Host)
├── src/ArchSpec.Abstractions           C#  ports (IReportSession, …) — unchanged role
├── src/ArchSpec.Host                   C#  web surface — thin
└── src/ArchSpec.LanguageServer         C#  LSP host → calls Modeling.Parse + Execution.Core
```

`ArchSpec.Core` becomes a **transitional shim** (re-exports Execution + Modeling interop) until downstream planets update package refs — then removed.

### 2. Modeling owns (F#)

| Package | Owns | Replaces (transitional C#) |
|---------|------|---------------------------|
| `ArchSpec.Modeling.Core` | `ArchSpecDocument` spine, file-kind DU, `ArchSpecDiagnostic`, `SourceSpan` | `Model/*` records → F# DU + `[<CLIMutable>]` export where C# needs records |
| `ArchSpec.Modeling.Parse` | all `Parsing/*`, `Lexing/*`, include graph at parse boundary | ~8.5k LOC C# parsers |
| `ArchSpec.Modeling.Validation` (optional v2) | cross-file rules, layout scope, SQL-readonly lint at declare-time | `Validation/*`, parts of `Analysis/` |

**File roots** (planet SSOT — [ADR-0017](ARCHSPEC-ADR-0017-file-includes-and-stdlib.md)):

```text
.archspec · .dashdiagram · .dashlayout · .dashpalette · .dashpresentation
.dashtransform · .dashinclude · .dashcatalog · .dashtooltip · …
```

One Modeling parse entry per root kind; **planet-owned** lexer + token layer (`@` roots, `end kind id`, `end on click`, same-line properties) — richer than federation GDL `BlockReader` today (line-level `end keyword` only).

### 3. Execution owns (C#)

| Package | Owns | Stays C# because |
|---------|------|------------------|
| `ArchSpec.Execution.Core` | `SpecResolver`, effective model merge, `ArchSpecWorkspaceIndex`, `ArchSpecProject` orchestration | IO, host integration, federation `AuthoringProjectLoader` interop |
| `ArchSpec.Execution.Runtime` | filter bind, chart/matrix payload builders, diagram plugin resolution | runtime mechanics, connector calls |
| `ArchSpec.Execution.Compilation` | `QueryCompiler`, parameterized SQL | integrates with connectors |
| `ArchSpec.Connectors.*` | SqlServer, … | unchanged |
| `ArchSpec.Host` / Studio | surfaces | [ADR-0047](ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md) |

Execution **maps** Modeling IR to runtime DTOs — does not re-parse text except through Modeling APIs.

### 4. Federation boundary (reference, not merge)

| | Federation (Authoring Guild) | ArchSpec (this repo) |
|--|------------------------------|----------------------|
| Grammar | `*.{quarry}.gdl` | `.archspec`, `.dashdiagram`, … |
| Modeling packages | `Platform.Modeling.Gdl.*` | `ArchSpec.Modeling.*` |
| Block / parse kit | `BlockReader` (line-level; catalog quarries) | **not used** — premature; own token layer |
| Project imports | `AuthoringProjectLoader` / `GdlProject` | `ArchSpecProject` may keep thin C# shim → federation |
| CDP LRC | `Platform.Execution.Language` + `Adapters.Gdl` | `ArchSpec.Modeling.Language.Adapters.ArchSpec` (planet LRC backend) |

ArchSpec **does not** take a dependency on federation Block Kit in M0–M6. Lexical overlap (`end keyword`, `#` comments) is coincidental, not a shared library contract. If GDL later needs token-aware blocks (`end card id`, `@` roots), federation **may** study ArchSpec Modeling — not the other way around today.

ArchSpec **does not** copy `GdlFragment` or adopt federation quarry names in this ADR.

### 5. F# rationale (planet choice)

**Normative first principle:** [ADR-0051](ARCHSPEC-ADR-0051-language-affinity-modeling-execution.md) — hard model (parse, graph algebra, IR laws) → F# because language fit; mechanics → C#. Same rule as [GUIDERS-FSHARP-ADR-0002](https://github.com/AI-Guiders/guiders-fsharp/blob/main/docs/adr/GUIDERS-FSHARP-ADR-0002-model-guild-fsharp-ownership.md) §13. This section records planet-specific consequences only:

- block/module grammar is **algebraic** — DU + exhaustive `match` vs 900-line `TryKeyword` ladders;
- diagnostic accumulation (ref list, partial AST) vs throw-on-error;
- planet-owned **token lexer** — no forced fit to federation line-level `BlockReader`;
- Host / Blazor / connectors stay idiomatic C# with `[<CLIMutable>]` or thin mapper at the boundary.

Package map and migration: this ADR ([0048](ARCHSPEC-ADR-0048-modeling-execution-split-fsharp.md)); **why** F#/C#: [0051](ARCHSPEC-ADR-0051-language-affinity-modeling-execution.md).

### 6. Public API stability

v0 consumers (`ArchSpecParser.Parse`, `DashboardDocument`) remain on **`ArchSpec.Execution.Core`** facade:

```csharp
// Execution facade — stable for Host, Studio, tests
public static class ArchSpecParser
{
    public static DashboardDocument Parse(string text, string? specDirectory = null, …)
        => ArchSpecExecutionPipeline.Parse(text, specDirectory, …);
}
```

Internal flow:

```text
text ──► Modeling.Parse ──► ArchSpecDocument (F#)
              │
              ▼
       Execution.Core maps ──► DashboardDocument (C# record, transitional)
              │
              ▼
       Execution.Runtime / session
```

Long-term: expose Modeling IR types to Studio/LSP; C# `DashboardDocument` becomes a projection or `[<CLIMutable>]` export — not a second SSOT.

### 7. Interop rules

- F# Modeling types crossing to C#: `[<CLIMutable>]` records or explicit mapper module in `Execution.Core`.
- F# tests own conformance vectors (`tests/ArchSpec.Modeling.Parse.Tests`).
- C# integration tests stay on `Execution.*` facades (`ArchSpec.Core.Tests` → rename).

## Migration phases

```text
M0  ADR-0048 + solution scaffold (first F# projects in dash-spec)
M1  ArchSpec.Modeling.Core — diagnostic + span types; parity with ArchSpecDiagnostic
    · **M1 (Execution, Phase II II1):** `ArchSpec.Execution.Core` scaffold — `ArchSpecProject` + `SpecFragmentPaths` extracted from `ArchSpec.Core` (2026-09-12)
M2  ArchSpec.Modeling.Parse — pilot: .dashlayout or .dashcatalog (smallest roots)
M3  Execution.Core extracts SpecResolver; references Modeling.Parse
M4  Port .archspec / @dashboard / @card (largest surface — incremental per parser file)
M5  Port fragment kinds (.dashdiagram, .dashpalette, …)
M6  Remove C# Parsing/*; ArchSpec.Core shim → split packages
M7  Modeling.Validation + CLI `archspec validate` ([ADR-0047](ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md) v1.1)
M8  CDP LRC backend for `.archspec` (planet extension; federation LRC baseline)
```

**Non-big-bang:** new grammar work lands in F# Modeling from M2 onward; C# parsers touched only for bugfix until ported.

### M5 progress (2026-09-14)

Fragment roots wired through `ModuleParseRegistration` (F# SSOT → Execution bridge → Core shim):

| Root | F# SSOT | Bridge | Notes |
|------|---------|--------|-------|
| `.dashlayout` | ✅ | ✅ | M2 pilot |
| `.dashcatalog` | ✅ | ✅ | M2 |
| `.dashtooltip` | ✅ | ✅ | file + inline body slice |
| `.dashtransform` | ✅ | ✅ | PropertyBlockParser spine |
| `.dashpalette` | ✅ | ✅ | const/color resolver + mappings |
| `.dashpresentation` | ✅ | ✅ | includes merged in Execution (`SpecIncludeResolver`) |
| `.dashdiagram` | ✅ | ✅ | KindRegistry + include merge in Execution |
| `@tab` / shell | ✅ | ✅ | M4 — `DocumentModuleParser` + `DashboardShellParser` F# SSOT |

**M5:** complete (all standalone fragment roots).

### M6 progress (2026-09-14)

Deleted duplicate C# document parse bodies (F# `ArchSpec.Modeling.Parse` is SSOT):

| Removed (C#) | Kept in C# (not SSOT) |
|--------------|------------------------|
| `CardParser`, `FilterParser`, `DashboardShellParser`, `TabParser`, `TabModuleParser` | `DocumentParseBridge`, `*ModuleParser` shims, `ArchSpecParser`, `DashboardComposer` |
| `IncludeExpander`, card sub-parsers, `DiagramParser`, `DataSourceParser`, chrome/toolbar layout parsers | `Lexing/*`, `ParserUtilities`, `PropertyBlockParser` (LSP/tests) |
| `PaletteColorResolver` (duplicate of F# palette resolver) | `SpecIncludeResolver`, `SpecLibrary*`, `DiagramKindRegistry`, `InspectPresentationParser`, SQL validators |

**Tests:** `ArchSpec.Core.Tests` 266/267 pass (known pre-existing heatmap pivot fail).

### M7 progress (2026-09-14)

F# parse path invokes cross-field validation via `DashboardValidationBridge` → Execution maps IR → Core `Analysis/*` (`ToolbarAnalyzer`, `FilterPlacementAnalyzer`, `PageAnalyzer`, `TabAnalyzer`). CLI `ArchSpec.Host validate` unchanged (orchestrates parse + validation).

### M8 progress (2026-09-14)

Planet LRC backend shipped:

| Component | Location |
|-----------|----------|
| `ArchSpecLanguageBackend` | `ArchSpec.Modeling.Language.Adapters.ArchSpec` |
| Federation path id | `LanguageIds.Dashspec` + `LanguagePathRules` (`.archspec`, `.dashdiagram`, …) |
| CDP host registration | `CdpLanguageResolverHost` + `BufferLanguageRules.IsLrcLanguage` |

Verbs v1: `get_diagnostics`, `get_document_symbols` (dashboard outline on `.archspec`).

**Phase II transition status (2026-09-14):**

| Phase | Status | Remaining |
|-------|--------|-----------|
| M0–M3 scaffold | ✅ | — |
| M5 fragments | ✅ | — |
| M4 `.archspec` body | ✅ | F# SSOT + `DocumentParseBridge` |
| M6 C# parser removal | ✅ | ~4.7k LOC duplicate document-layer parsers removed; lexing + bridges + `SpecIncludeResolver` / `DiagramKindRegistry` / `PropertyBlockParser` retained |
| M7 Validation | ✅ | F# `DashboardValidationBridge` → Core Analysis; CLI validate |
| M8 LRC backend | ✅ | `ArchSpecLanguageBackend` in federation LRC + CDP host |

**Phase II gate (ADR-0051 §4b):** Execution routes `@dashboard` / `@tab` through F# `DashboardComposer.parse` → `DocumentModelMapper` — **met** (2026-09-14).

## Consequences

- Clear seam aligned with federation Modeling/Execution — easier for operators moving between guiders-fsharp and dash-spec.
- Parser maintenance cost drops as F# DU + token-layer patterns replace C# sprawl.
- [ADR-0047](ARCHSPEC-ADR-0047-platform-surfaces-viewer-split.md) package map updates: `ArchSpec.Core` → `Modeling.*` + `Execution.*`.
- Studio / Host / LSP share one parse SSOT; surfaces stay thin.
- Internal refactor only — no product commitment on GDL rebrand or public authoring until Studio.

## Non-goals

- Merging `.archspec` into federation `*.{quarry}.gdl` or GDL «edition» branding (deferred — post-Studio discussion).
- Rewriting Host, connectors, or EF in F#.
- Mandatory CDP integration in M0–M6.
- Taking a dependency on federation `BlockReader` / Authoring block kit (premature — archspec grammar is token-rich).
- Deleting C# `DashboardDocument` in v1 of the split (projection/shim until consumers migrate).

## References

- [GUIDERS-FEDERATION-CONSTITUTION](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/GUIDERS-FEDERATION-CONSTITUTION.md) — planets are not federation SSOT
- [GUIDERS-ADR-0048](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/adr/GUIDERS-ADR-0048-authoring-quarry-family.md) — Authoring Guild vs planet grammars
- [GUIDERS-FSHARP-ADR-0002](https://github.com/AI-Guiders/guiders-fsharp/blob/main/docs/adr/GUIDERS-FSHARP-ADR-0002-model-guild-fsharp-ownership.md) — federation Modeling/Execution precedent (pattern only)
- `ArchSpec.Core/Parsing/` — current C# parser surface (~8.5k LOC); `BlockSyntax.cs` / `TokenReader.cs` — port targets for F# Modeling
