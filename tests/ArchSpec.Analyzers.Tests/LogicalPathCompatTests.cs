using Xunit;

namespace ArchSpec.Analyzers.Tests;

public sealed class LogicalPathCompatTests
{
    [Theory]
    [InlineData(@"D:\repo\src\ArchSpec.Execution.Runtime\X.cs", "src/ArchSpec.Execution.Runtime")]
    [InlineData(@"/home/user/dash-spec/connectors/SqlServer/Foo.cs", "connectors")]
    public void ContainsLayerSegment_matches_platform_style_paths(string physical, string prefix)
    {
        Assert.True(LogicalPathCompat.ContainsLayerSegment(physical, prefix));
    }
}
