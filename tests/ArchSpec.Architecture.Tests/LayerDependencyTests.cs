using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly HostAssembly = typeof(ArchSpec.Host.Configuration.HostServiceCollectionExtensions).Assembly;
    private static readonly Assembly PresentationAssembly = typeof(ArchSpec.Presentation.Filters.FilterLargeListOptions).Assembly;
    private static readonly Assembly RuntimeAssembly = typeof(ArchSpec.Execution.Runtime.LabelFormat).Assembly;
    private static readonly Assembly VizAssembly = typeof(ArchSpec.Viz.CardRenderResult).Assembly;
    private static readonly Assembly FiltersAssembly = typeof(ArchSpec.Filters.FilterWidgetRenderContext).Assembly;
    private static readonly Assembly CompilationAssembly = typeof(ArchSpec.Execution.Compilation.ReportCompiler).Assembly;
    private static readonly Assembly SurfaceBlazorAssembly = typeof(ArchSpec.Surface.Blazor.Configuration.ViewerSurfaceServiceCollectionExtensions).Assembly;
    private static readonly Assembly CompositionAssembly = typeof(ArchSpec.Composition.ViewerPluginHost).Assembly;

    [Fact]
    public void Host_must_not_reference_Presentation()
    {
        var result = Types.InAssembly(HostAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Presentation")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    /// <summary>
    /// ADR-0103: поверхность читает F#-IR напрямую (модель — SSOT), но не разбирает
    /// и не компилирует текст сама — всё чтение/парсинг .ds идёт только через плагин
    /// компилятора (<c>IReportCompiler</c> / <c>language_ds</c>).
    /// </summary>
    [Fact]
    public void Host_must_not_parse_or_compile_archspec()
    {
        var result = Types.InAssembly(HostAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "ArchSpec.Execution.Parsing.ArchSpecParser",
                "ArchSpec.Execution.Parsing.CatalogReader",
                "ArchSpec.Modeling.Parse.UnitProjector",
                "ArchSpec.Modeling.Parse.Lexing",
                "ArchSpec.Modeling.Parse.Syntax",
                "ArchSpec.Modeling.Parse.Document.ArchSpecCompiler",
                "ArchSpec.Modeling.Parse.Document.DashboardComposer",
                "ArchSpec.Modeling.Parse.Document.DashboardParser",
                "ArchSpec.Modeling.Parse.Document.DocumentProjector",
                "ArchSpec.Modeling.Parse.Document.TabParser",
                "ArchSpec.Modeling.Parse.Catalog.CatalogParser")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Execution_Runtime_must_not_reference_Host()
    {
        var result = Types.InAssembly(RuntimeAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Host")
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
    public void Filters_must_not_reference_Host()
    {
        var result = Types.InAssembly(FiltersAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Host")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Execution_Runtime_must_not_reference_SqlClient()
    {
        var result = Types.InAssembly(RuntimeAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.Data.SqlClient")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }
    [Fact]
    public void Execution_Compilation_must_not_reference_AspNetCore()
    {
        var result = Types.InAssembly(CompilationAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Execution_Runtime_must_not_reference_AspNetCore()
    {
        var result = Types.InAssembly(RuntimeAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Surface_Blazor_must_not_reference_Host()
    {
        var result = Types.InAssembly(SurfaceBlazorAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Host")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Composition_must_not_reference_Host()
    {
        var result = Types.InAssembly(CompositionAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchSpec.Host")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join("; ", result.FailingTypeNames ?? []));
    }

    /// <summary>
    /// ADR-0117: the composition kernel does not OWN a UI dependency — no FrameworkReference,
    /// no AspNetCore package in its csproj, no AspNetCore types in its code. The transitive
    /// closure still reaches AspNetCore by design (builtin viz plugins are Razor libraries;
    /// ArchSpec.Viz/Filters render contexts are Blazor-shaped) — that layer split is out of
    /// this ADR's scope, so the guard asserts ownership, not closure.
    /// </summary>
    [Fact]
    public void Composition_must_not_own_AspNetCore_dependency()
    {
        var repoRoot = FindRepoRoot();
        var csproj = Path.Combine(repoRoot, "src", "ArchSpec.Composition", "ArchSpec.Composition.csproj");
        Assert.True(File.Exists(csproj), $"csproj not found: {csproj}");
        Assert.DoesNotContain("AspNetCore", File.ReadAllText(csproj), StringComparison.OrdinalIgnoreCase);

        var kernelCs = Directory.EnumerateFiles(
            Path.Combine(repoRoot, "src", "ArchSpec.Composition"),
            "*.cs", SearchOption.AllDirectories);
        foreach (var file in kernelCs)
        {
            Assert.DoesNotContain(
                "Microsoft.AspNetCore",
                File.ReadAllText(file),
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Surface_Blazor_and_Composition_must_not_reference_Radzen()
    {
        var surfaceResult = Types.InAssembly(SurfaceBlazorAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("Radzen", "Radzen.Blazor", "ArchSpec.Plugin.Viz.RadzenUI", "ArchSpec.Stack.Radzen")
            .GetResult();
        Assert.True(surfaceResult.IsSuccessful, string.Join("; ", surfaceResult.FailingTypeNames ?? []));

        var compositionResult = Types.InAssembly(CompositionAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("Radzen", "Radzen.Blazor", "ArchSpec.Plugin.Viz.RadzenUI", "ArchSpec.Stack.Radzen")
            .GetResult();
        Assert.True(compositionResult.IsSuccessful, string.Join("; ", compositionResult.FailingTypeNames ?? []));
    }

    [Fact]
    public void Surface_Blazor_and_Host_must_not_reference_CommandPlane()
    {
        var surfaceResult = Types.InAssembly(SurfaceBlazorAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AIGuiders.Platform.Execution.CommandPlane",
                "AIGuiders.Platform.Authoring.Command.Catalog",
                "AIGuiders.Platform.Modeling.Gdl.Command",
                "ArchSpec.Plugin.Commands")
            .GetResult();
        Assert.True(surfaceResult.IsSuccessful, string.Join("; ", surfaceResult.FailingTypeNames ?? []));

        var hostResult = Types.InAssembly(HostAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AIGuiders.Platform.Execution.CommandPlane",
                "AIGuiders.Platform.Authoring.Command.Catalog",
                "AIGuiders.Platform.Modeling.Gdl.Command",
                "ArchSpec.Plugin.Commands")
            .GetResult();
        Assert.True(hostResult.IsSuccessful, string.Join("; ", hostResult.FailingTypeNames ?? []));
    }

    [Fact]
    public void Composition_must_not_reference_UI_plugins()
    {
        var referencedAssemblies = CompositionAssembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(n => n.StartsWith("ArchSpec.Plugin.", StringComparison.OrdinalIgnoreCase)
                     || n.StartsWith("ArchSpec.Stack.", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(referencedAssemblies);
    }

    [Fact]
    public void Modeling_Parse_must_have_zero_ModuleParser_types_and_UI_layers_must_not_reference_parsers()
    {
        var parseAssembly = typeof(ArchSpec.Modeling.Parse.UnitProjector).Assembly;
        var moduleParserTypes = parseAssembly
            .GetTypes()
            .Where(t => t.Name.EndsWith("ModuleParser", StringComparison.Ordinal))
            .Select(t => t.FullName ?? t.Name)
            .ToArray();

        Assert.Empty(moduleParserTypes);

        var forbiddenParsers = parseAssembly
            .GetTypes()
            .Where(t => t.FullName is not null &&
                        (t.Name.EndsWith("Projector", StringComparison.Ordinal) ||
                         t.Name.EndsWith("Parser", StringComparison.Ordinal)))
            .Select(t => t.FullName!)
            .ToArray();

        Assert.NotEmpty(forbiddenParsers);

        var assembliesToCheck = new[]
        {
            HostAssembly,
            SurfaceBlazorAssembly,
            PresentationAssembly,
            VizAssembly,
            FiltersAssembly,
        };

        foreach (var asm in assembliesToCheck)
        {
            var result = Types.InAssembly(asm)
                .ShouldNot()
                .HaveDependencyOnAny(forbiddenParsers)
                .GetResult();
            Assert.True(result.IsSuccessful, $"{asm.GetName().Name}: " + string.Join("; ", result.FailingTypeNames ?? []));
        }
    }

    [Fact]
    public void Stack_controls_live_in_their_owning_stack_assembly()
    {
        var selfMadeStack = new ArchSpec.Stack.SelfMade.SelfMadeRenderStack();
        var selfMadeAsm = typeof(ArchSpec.Stack.SelfMade.SelfMadeRenderStack).Assembly;
        Assert.Equal(selfMadeAsm, selfMadeStack.Controls.ViewSwitchComponent.Assembly);
        Assert.Equal(selfMadeAsm, selfMadeStack.Controls.ButtonComponent.Assembly);
        Assert.Equal(selfMadeAsm, selfMadeStack.Controls.SidebarComponent.Assembly);
        Assert.Equal(selfMadeAsm, selfMadeStack.Controls.TabBarComponent.Assembly);
    }

    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ArchSpec.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.True(dir is not null, "ArchSpec.slnx not found upward from test bin");
        return dir!.FullName;
    }
}
