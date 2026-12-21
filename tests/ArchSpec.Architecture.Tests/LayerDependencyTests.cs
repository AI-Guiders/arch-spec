using ArchSpec.Testing;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class LayerDependencyTests
{
    [Fact]
    public void Solution_satisfies_archspec_topology()
    {
        var result = ArchSpecDocument
            .FromProject("specs/archspec/archspec.asproj")
            .Verify("ArchSpec.slnx", "roslyn", "archunitnet");

        Assert.True(result.IsSatisfied, result.ToString());
    }
}
