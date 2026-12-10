---
type: ADR
id: ARCHSPEC-ADR-0135
title: "Плагин компилятора языка (language_ds / IReportCompiler), стандартные презентационные пресеты в stdlib и отказ от нетипизированных дефолтов"
status: "Accepted"
implementation: "Реализован в ArchSpec.Compiler.Contract (IReportCompiler), ArchSpecLanguageBuiltinPlugin (id = language_ds), ArchSpecContributorRegistry (авто-обнаружение embedded stdlib/**/*.as из плагинов), ArchSpecParseOptionsProvider (AST-извлечение ключей презентаций без C#-массивов строк), stdlib/presentation/table_compact.as и table_detail.as (namespace ArchSpec.Std), ClauseKind.UsePresetClause и типизированных DU TableColumnSize / TableColumnAlign / TableSortDirection / ArchSpecBlockKeyword. Защищено архитектурным тестом LayerDependencyTests.Host_must_not_parse_or_compile_archspec."
date: 2026-11-23
tags: [archspec, adr, compiler, plugin, stdlib, presentation, ast, architecture]
language: ru-RU
relates:
  - ARCHSPEC-ADR-0076
  - ARCHSPEC-ADR-0103
  - ARCHSPEC-ADR-0130
  - ARCHSPEC-ADR-0131
  - ARCHSPEC-ADR-0132
---

# ARCHSPEC-ADR-0135: Плагин компилятора языка (`language_ds` / `IReportCompiler`), стандартные презентационные пресеты в `stdlib` и отказ от нетипизированных дефолтов

## Context

1. **Прямые вызовы парсера `.as` из `ArchSpec.Host` и `ArchSpec.Execution.Compilation`.**
   До настоящего решения `ArchSpec.Host`, `ReportSpecBootstrap` и `ArchSpecDefaultShell` напрямую вызывали статические фасады `ArchSpecParser.Compile`, `CatalogReader`, `HostModuleParser` и `RuntimeModuleParser`. Это связывало хост с конкретным текстовым представлением `.as` и мешало как подмене фронтенда компиляции (например, на загрузчик предкомпилированных пакетов), так и чистому разделению микроядра и языковых плагинов (ADR-0131).

2. **Скрытые дефолты и строковые списки свойств в C#-коде.**
   Значения по умолчанию для таблиц и диаграмм (`visible_rows`, `size`, `column_size`, `align`, `grid_lines`, `markers`) частично задавались в C#-компонентах (`TypedTableGrid`, `RadzenCardViz`), а допустимые ключи презентаций дублировались строковым массивом `PresentationProperties` в `ArchSpecParseOptionsProvider`.

3. **Строковая типизация в AST (`DirectiveClause("use", ...)` и `ArchSpecBlockKeyword.Other`).**
   Директива наследования пресетов `use <preset>` и ряд блочных ключевых слов (`when`, `table`, `columns`, `entry`, `import`) обрабатывались через строковые сравнения вместо явных кейсов F# Discriminated Unions.

## Decision

### 1. Контракт `IReportCompiler` и встроенный плагин `language_ds`

В `ArchSpec.Compiler.Contract` вводится единый порт компиляции и чтения модулей спецификации **`IReportCompiler`**:

- `Compile(string text, string? specDirectory, ArchSpecParseOptions? options)`
- `Parse(string text, ArchSpecParseOptions? options)`
- `Validate(string text, string? specDirectory, ArchSpecParseOptions? options)`
- `ReadCatalog(string catalogFilePath)` / `ParseCatalog(string text, string? directory)`
- `TryLoadHostConfiguration(string? specDirectory, out HostModuleConfiguration config)`
- `ReadRuntimePath(string text)` / `ParseRuntimeFile(string runtimeFilePath)` / `ResolveRuntimeConfigPath(...)`

Реализация этого контракта вынесена во встроенный плагин **`ArchSpecLanguageBuiltinPlugin`** (`id = "language_ds"`), регистрирующий `IReportCompiler` в DI-контейнере.

В `ArchSpec.Architecture.Tests` добавлен тест **`LayerDependencyTests.Host_must_not_parse_or_compile_archspec`**, запрещающий любое прямое обращение к `ArchSpecParser`, `CatalogReader`, `HostModuleParser` и `RuntimeModuleParser` из `ArchSpec.Host`.

### 2. Авто-обнаружение `stdlib/**/*.as` из плагинов и каскад презентационных пресетов

1. `ArchSpecContributorRegistry` автоматически обнаруживает встроенные ресурсы `stdlib/**/*.as` во всех зарегистрированных сборках плагинов (по конвенции имени ресурса `.stdlib.`).
2. `ArchSpecParseOptionsProvider` извлекает допустимые ключи свойств презентации напрямую из AST (`ArchSpecAstNode.PropertyAssignment`) встроенных модулей `stdlib/presentation/*.as` через `ArchSpecSurfaceSyntax.parse` — без зашитых в C# строковых списков.
3. В `stdlib/presentation/` (`namespace ArchSpec.Std`) добавлены стандартные табличные пресеты:
   - **`table_compact.as`**: `size = content`, `column_size = content`, `align = left`, `visible_rows = 8`, `page_size = 0`, `frozen_columns = 0`, `grouping = off`.
   - **`table_detail.as`**: `size = content`, `column_size = content`, `align = left`, `visible_rows = 15`, `page_size = 15`, `frozen_columns = 0`, `grouping = off`.
4. Прикладные презентации каталога наследуют базовые пресеты через `use table_compact` / `use table_detail` и переопределяют только отличия. Каскад разрешения свойств строго детерминирован:
   $$\text{stdlib preset (ArchSpec.Std)} \longrightarrow \text{project presentation (.as)} \longrightarrow \text{diagram columns \{ ... \}}$$

### 3. Строгая типизация AST и доменных свойств таблиц

1. В `ArchSpecAstNodes.fs` и `ArchSpecBlockKeyword.fs` строковые фолбэки заменены на явные кейсы DU:
   - `ClauseKind.UsePresetClause of presetId: string`
   - `ArchSpecBlockKeyword.When | Table | Columns | Entry | ImportBlock`
   - `ArchSpecKeyword.Use`
2. Для управления размером и выравниванием таблиц и столбцов введены доменные DU:
   - `TableColumnSize = Content | Header | Cells | Fill`
   - `TableColumnAlign = Left | Center | Right | Justify`
   - `TableSortDirection = Asc | Desc`

## Consequences

- **Полная изоляция хоста от парсера `.as`:** `ArchSpec.Host` работает исключительно через `IReportCompiler`, что открывает прямую дорогу для загрузки предкомпилированных пакетов отчётов (см. `ARCHSPEC-ADR-0136`).
- **Единый источник дефолтов в `.as`:** все презентационные умолчания описаны декларативно на самом языке ArchSpec в `stdlib/presentation/*.as` и видны авторам.
- **Отсутствие строковой магии в F#-ядре:** сопоставление с образцом в компиляторе работает по исчерпывающим DU без сравнений сырых строк.
