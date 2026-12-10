using Xunit;

namespace ArchSpec.Analyzers.Tests;

public sealed class ArchSpecLayerPathsTests
{
    [Theory]
    [InlineData(@"D:\open\dash-spec\connectors\ArchSpec.Connector.SqlServer\X.cs", true)]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Execution.Runtime\X.cs", false)]
    public void IsConnectorAcquisitionLayer(string path, bool expected) =>
        Assert.Equal(expected, ArchSpecLayerPaths.IsConnectorAcquisitionLayer(path));

    [Theory]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Execution.Runtime\X.cs", true)]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Core\X.cs", false)]
    public void IsExecutionRuntimeLayer(string path, bool expected) =>
        Assert.Equal(expected, ArchSpecLayerPaths.IsExecutionRuntimeLayer(path));

    [Theory]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Execution.Runtime\X.cs", true)]
    [InlineData(@"D:\open\dash-spec\connectors\ArchSpec.Connector.SqlServer\X.cs", false)]
    public void IsUntypedRowBagForbiddenLayer(string path, bool expected) =>
        Assert.Equal(expected, ArchSpecLayerPaths.IsUntypedRowBagForbiddenLayer(path));

    [Theory]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Execution.Compilation\ArchSpecDocGenerator.cs", true)]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Execution.Core\Parsing\ArchSpecDocMarkupCompiler.cs", true)]
    [InlineData(@"D:\open\dash-spec\plugins\portal\ArchSpec.Plugin.Portal.Radzen\Components\RadzenDocPortal.razor", true)]
    [InlineData(@"D:\open\dash-spec\src\ArchSpec.Execution.Compilation\Dialects\TSqlXlsxOpenRowSet.cs", false)]
    public void IsTextBoundaryInvariantEnforcedFile(string path, bool expected) =>
        Assert.Equal(expected, ArchSpecLayerPaths.IsTextBoundaryInvariantEnforcedFile(path));
}
