using ArchSpec.Execution.Parsing;
using Xunit;

namespace ArchSpec.Core.Tests;

public sealed class ImportMergePolicyTests
{
    [Fact]
    public void OrderGlobPaths_sorts_ordinal_ignore_case()
    {
        var ordered = ImportMergePolicy.OrderGlobPaths(
            ["b.as", "A.as", "a.as"]);
        Assert.Equal(["A.as", "a.as", "b.as"], ordered);
    }
}
