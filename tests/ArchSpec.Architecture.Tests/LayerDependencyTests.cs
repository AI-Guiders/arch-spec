using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly HostAssembly = typeof(ArchSpec.Host.Configuration.HostServiceCollectionExtensions).Assembly;
    private static readonly Assembly VizAssembly = typeof(ArchSpec.Viz.CardRenderResult).Assembly;
    private static readonly Assembly SurfaceBlazorAssembly = typeof(ArchSpec.Surface.Blazor.SurfaceAssemblyMarker).Assembly;
    private static readonly Assembly CompositionAssembly = typeof(ArchSpec.Composition.ViewerPluginHost).Assembly;
    private static readonly Assembly ArchitectureAssembly = typeof(ArchSpec.Architecture.ArchitectureSpec).Assembly;

    [Fact]
    public void Host_must_not_reference_legacy_BI_assemblies()
    {
        var result = Types.InAssembly(HostAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "ArchSpec.Execution",
                "ArchSpec.Presentation",
                "ArchSpec.Filters",
                "ArchSpec.Connector.WitDb")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Viz_must_not_reference_Host()
    {
        var result = Types.InAssembly(VizAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Host")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Composition_must_not_reference_Host_or_Surface()
    {
        var result = Types.InAssembly(CompositionAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("ArchSpec.Host", "ArchSpec.Surface.Blazor")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Architecture_must_not_reference_Host_or_Blazor()
    {
        var result = Types.InAssembly(ArchitectureAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("ArchSpec.Host", "ArchSpec.Surface.Blazor", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Surface_must_not_reference_Host()
    {
        var result = Types.InAssembly(SurfaceBlazorAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Host")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }
}
