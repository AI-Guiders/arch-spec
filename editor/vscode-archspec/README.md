# ArchSpec for VS Code / Cursor

Syntax highlighting, snippets, and **LSP** (diagnostics, completion, go-to-definition) for ArchSpec DSL files.

> TextMate grammar is **best-effort**. Trust **LSP diagnostics** (same parser as Host).

## Files

| Extension | Role |
|-----------|------|
| `.archspec` | tab / dashboard modules |
| `.dashdiagram` | diagram presets |
| `.dashpresentation` | chart chrome presets |
| `.dashlayout` | layout boards |
| `.dashcatalog` | catalog entries |
| `.dashpalette` | color palettes |
| `.dashinclude` | include bundles |

## Install (VSIX — обычное расширение)

1. Собрать и установить одной командой:

   ```powershell
   ./scripts/install-vscode-extension.ps1 -Build -Force
   ```

   По умолчанию ставит в **Cursor** (если `cursor` в PATH), иначе в **VS Code**.

   ```powershell
   ./scripts/install-vscode-extension.ps1 -Build -Force -Target Code
   ./scripts/install-vscode-extension.ps1 -Build -Force -Target Cursor
   ```

   Только установить уже собранный VSIX (без rebuild):

   ```powershell
   ./scripts/install-vscode-extension.ps1 -Force
   ```

2. Или вручную: Cursor / VS Code → **Extensions** → **⋯** → **Install from VSIX…**

3. После обновления: **Developer: Reload Window**.

4. Нужен **dotnet** в PATH (для bundled `server/ArchSpec.LanguageServer.dll`). Других настроек не требуется.

## Install (dev — F5)

1. Publish language server into extension bundle:

   ```powershell
   ./scripts/publish-language-server.ps1 -Configuration Release
   ```

2. Install npm deps:

   ```powershell
   cd editor/vscode-archspec
   npm install
   ```

3. In VS Code / Cursor: open `editor/vscode-archspec` → **F5** (Extension Development Host).

   LSP starts automatically (`archspec.languageServerEnabled`, default `true`). Bundled server: `server/ArchSpec.LanguageServer.dll`.

4. Optional override: `archspec.languageServerPath` — path to custom `ArchSpec.LanguageServer.dll`.

5. Optional CLI validate (redundant with LSP): set `archspec.hostDll` to `ArchSpec.Host.dll` and enable `archspec.validateOnSave`.

## LSP features

| Feature | Notes |
|---------|--------|
| **Diagnostics** | on open / change / save; line/column from parser offsets |
| **Completion** | diagram / chrome preset ids, keywords (namespace/`import` completion is not implemented yet) |
| **Go to definition** | `diagram foo`, `chrome use bar` (namespace imports are not implemented yet) |

Command: **ArchSpec: Restart Language Server**.

## Commands (CLI fallback)

| Command | Action |
|---------|--------|
| **ArchSpec: Validate Current File** | `dotnet ArchSpec.Host.dll validate <file>` |
| **ArchSpec: Validate All Spec Files in Workspace** | all `*.archspec`, `*.dashdiagram`, … |

## Snippets

| Prefix | Inserts |
|--------|---------|
| `dstab` | `@tab` module shell |
| `dscard` | structured `card` |
| `dsdiagram` | `@diagram` + `chrome use` |
| `dsfilter` | `filter` bind/show |
| `dschrome` | `chrome use` block |
| `dspresentation` | `@presentation` file |

## Roadmap

- [ ] Hover / signature help
- [ ] Notepad++ UDL export from shared keyword list
