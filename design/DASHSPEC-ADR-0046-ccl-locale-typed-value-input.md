---
type: ADR
id: ARCHSPEC-ADR-0046
title: "CCL locale typed value input (ArchSpec adapter)"
status: "Accepted"
date: 2026-08-31
tags: [archspec, adr]
language: ru
---

# ARCHSPEC-ADR-0046: CCL locale typed value input (ArchSpec adapter)

## Decision

ArchSpec Host adapts GUIDERS-ADR-0037:

- `IDashboardCultureAmbient` — request culture, not hardcoded ru-RU.
- `DashboardSlashConstructorHost` wires `SlashCompletionOptions` (registry + segment provider + culture).
- CCL: Tab completes path; locale date stream after path; constructor session survives arg-tail typing.
- `DateConstructorSegmentProvider` uses ambient culture for month labels.
- `ReadyWire` from platform guidance commits on Enter without wire memorization.

Wire SSOT remains `DateFilterPresets` at execute time.
