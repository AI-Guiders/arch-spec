using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class ArchboardCompilerTests(ArchitectureOracleFixture fixture)
    : IClassFixture<ArchitectureOracleFixture>
{
    [Fact]
    public void Embedded_archboard_portal_compiles_via_unified_lsigma_language()
    {
        var board = ArchboardCompiler.LoadEmbeddedPortal(fixture.Compiler);

        Assert.Equal("arch_portal", board.Id);
        Assert.Equal("ArchSpec", board.Title);
        Assert.Equal(["spec", "color_by", "engine", "status", "verify_code"], board.ToolbarItems);
        Assert.Equal(4, board.Filters.Count);
        Assert.Equal(["violations", "arch_graph"], board.LayoutSlots.Select(s => s.Id).ToArray());
        Assert.Equal([4, 8], board.LayoutSlots.Select(s => s.Weight).ToArray());

        var card = Assert.Single(board.Cards);
        Assert.Equal("arch_graph", card.Id);
        Assert.Equal("mermaid", card.DiagramKind);
        Assert.Equal("arch_default", card.Palette);
        Assert.Equal("arch_default", card.InteractionId);
        Assert.Contains(card.Interactions, r => r.Trigger == "LMB" && r.Target == "node" && r.Action == "focus");
        Assert.Contains(card.Interactions, r => r.Trigger == "<Esc>" && r.Target == "canvas" && r.Action == "clear_focus");
    }
}
