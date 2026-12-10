using ArchSpec.Composition.Plugins.Builtins;
using ArchSpec.Modeling.Parse.Layout;
using Microsoft.FSharp.Core;

namespace ArchSpec.Composition.Shell;

/// <summary>
/// Embedded default shell board (ADR-0111 §2): the <c>host.as</c> grid drawing is the single
/// no-silent-code default for documents that draw no grid of their own. Kernel-owned so every
/// composition root (web Host, dsc CLI) registers the same default — vocabulary parity
/// (ADR-0117 decision 3) includes the layout default.
/// </summary>
public static class ArchSpecDefaultShell
{
    private const string EmbeddedResourceName = "stdlib/layouts/default_shell.as";

    private static LayoutBoardDefinition? _board;

    /// <summary>The embedded default shell board: a regular ds layout module — a <c>grid</c>
    /// drawing plus the shell board — not code.</summary>
    public static LayoutBoardDefinition Board()
    {
        if (_board is { } board)
        {
            return board;
        }

        var text = ArchSpecLanguageBuiltinPlugin.Instance.ReadEmbeddedUnit(EmbeddedResourceName);
        return _board = ArchSpecLanguageBuiltinPlugin.Instance.ParseLayout(text);
    }

    /// <summary>The host default grid ([ADR-0111] §2) — from the embedded board, never code.</summary>
    public static LayoutDefinition DefaultGrid()
    {
        var board = Board();
        if (board.GridColumns <= 0)
        {
            throw new InvalidOperationException(
                "Embedded default host.as must carry a grid drawing: a 'grid [] [] …' block is required.");
        }

        return new LayoutDefinition { Columns = board.GridColumns };
    }

    /// <summary>Registers the grid default for the current process (both roots call this).</summary>
    public static void RegisterGridDefault() =>
        GridDefaultBridge.Default = FSharpOption<LayoutDefinition>.Some(DefaultGrid());
}
