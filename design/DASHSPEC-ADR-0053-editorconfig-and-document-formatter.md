---
type: ADR
id: ARCHSPEC-ADR-0053
title: "EditorConfig floor + ArchSpec document formatter (MLP)"
status: "Accepted"
date: 2026-09-16
tags: [archspec, adr]
language: ru
relates:
  - ARCHSPEC-ADR-0036
---

# ARCHSPEC-ADR-0053: EditorConfig floor + ArchSpec document formatter (MLP)

## Context

ArchSpec uses Basic-like blocks (`card` … `end card`, `report` … `end report`). EditorConfig universal keys cover indent/EOL hygiene only; there is no industry standard for `end`-keyword block layout. Studio and LSP hosts need a **single SSOT** for document text hygiene and structural reindent.

## Decision

### 1. Two-layer model (Prettier pattern)

| Layer | Source | Responsibility |
|-------|--------|----------------|
| **Universal floor** | `.editorconfig` | `indent_*`, `end_of_line`, `trim_trailing_whitespace`, `insert_final_newline` |
| **ArchSpec opinion** | `ArchSpecBlockFormatter` in `ArchSpec.Modeling.Parse` (bridge via `DocumentFormatBridge`) | Block-aware reindent + blank-line policy |

No custom brace-alignment keys — ArchSpec is not brace-primary (ADR-0036 `end` syntax).

### 2. Universal keys (honored by resolver)

Applied to document surfaces: `*.{archspec,dashlibrary,dashlayout,dashdiagram,dashpalette,dashcatalog,dashtooltip}` and Studio siblings (`*.sql`, `*.toml`).

### 3. `archspec_*` keys (formatter-only)

| Key | Default | Effect |
|-----|---------|--------|
| `archspec_format_on_save` | `true` | Save runs formatter + hygiene |
| `archspec_max_consecutive_blank_lines` | `1` | Collapse vertical whitespace |
| `archspec_indent_block_body` | `true` | +1 indent level after block opener lines |
| `archspec_preserve_blank_line_before_end` | `false` | Optional blank line before `end …` when body non-empty |
| `archspec_blank_line_between_blocks` | `true` | Blank line after `end …` before next sibling opener/content at same indent |

New `archspec_*` keys require formatter rule + test in the same PR.

### 4. Public API (`ArchSpec.Core.Authoring`)

- `EditorConfigResolver.ResolveForFile(absolutePath, searchRoot?)`
- `ArchSpecDocumentPipeline.Format(text, absolutePath, searchRoot?)`
- `ArchSpecDocumentPipeline.PrepareForSave(text, absolutePath, searchRoot?)`

LSP `textDocument/formatting` should call the same pipeline (thin glue, non-goal this leaf).

### 5. Block layout (canonical)

- `@dashboard` / module headers at column 0; body at +1 level per nesting.
- Block openers (`runtime`, `report`, `card`, `bind`, `layout grid`, `toolbar chrome`, `on click`, …) emit at current depth; body lines +1 when `archspec_indent_block_body = true`.
- `end <kind>` at opener depth (Basic-like), not parent depth.
- Legacy `{` / `}` blocks: depth +/- 1 (ADR-0036 dual syntax).

### 6. Non-goals

- Semantic reorder (cards, filters).
- `max_line_length` wrap.
- Roslyn `csharp_*` keys (C# uses federation SSOT when LanguageIntelligence ships).
- Custom `archspec_align_closing_brace` — rejected (no EditorConfig standard; DSL is `end`-primary).

## Verification

- `ArchSpec.Core.Tests`: resolver glob merge, formatter golden, `demo-soak.archspec` parse round-trip after format.
- Studio: save + Ctrl+Shift+F (STUDIO-ADR-0004).
### 7. Syntax tree + classification (IDE foundation)

Pipeline:

```
text → ArchSpecLexer → SyntaxTreeParser → SyntaxTree (structural SSOT)
                                      ↘ SyntaxTokenClassifier → ClassifiedSpans (highlight projection)
```

- `SyntaxTree.parse` builds a Roslyn-style structural tree (modules, blocks, lines, blank lines) with token leaves and expanded node spans.
- `ArchSpecSyntaxClassifier.classify` is a thin projection over the same tree (`SyntaxTree.classifiedSpans`).
- Public Core API: `ArchSpecSyntaxPipeline.Parse(text)` and `ArchSpecSyntaxPipeline.Classify(text)` (Execution.Core bridge).
- TextMate / tmLanguage remains best-effort for VS Code stub; Studio uses the classifier bridge, not a duplicate grammar.

