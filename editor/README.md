# ArchSpec editor tooling

Authoring plugins for the ArchSpec DSL (not Host runtime plugins).

| Tool | Path | Status |
|------|------|--------|
| VS Code / Cursor | [`vscode-archspec/`](vscode-archspec/) | v0.2 — syntax, snippets, **LSP** (diagnostics, completion, go-to-definition) |
| Notepad++ | [`notepad++/`](notepad%2B%2B/) | UDL stub (manual sync from VS Code keywords) |

## Grammar drift

TextMate / UDL подсветка — **best-effort**. Источник правды — `ArchSpec.Core` parser + `ArchSpec.Host validate`.

При изменении DSL: обновить `syntaxes/archspec.tmLanguage.json` (и опционально Notepad++ UDL). Семантика — **LSP** (`ArchSpec.LanguageServer`) и `ArchSpec.Host validate`.

## Language server

```powershell
./scripts/publish-language-server.ps1 -Configuration Release
```

Копирует `ArchSpec.LanguageServer.dll` (+ deps) в `editor/vscode-archspec/server/`. Extension поднимает LSP через `dotnet` + bundled DLL.

## Validate (CLI fallback)

```powershell
dotnet run --project src/ArchSpec.Host -- validate path/to/file.archspec
```

VS Code extension вызывает тот же entry point через `archspec.hostDll` (путь к собранному `ArchSpec.Host.dll`).
