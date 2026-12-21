using ArchSpec.Architecture;
using AIGuiders.Platform.Modeling.Language.Parse;
using AIGuiders.Platform.Modeling.Language.Parse.Core;
using AIGuiders.Platform.Modeling.Language.Parse.Document;
using AIGuiders.Platform.Modeling.Language.Parse.Project;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class AspecCompilerTests(ArchitectureOracleFixture fixture)
    : IClassFixture<ArchitectureOracleFixture>
{
    [Theory]
    [InlineData("platform.as")]
    [InlineData("architecture-oracle.as")]
    public void Repo_specs_compile_and_pass_on_both_engines(string specFileName)
    {
        var spec = fixture.Compiler.Compile(fixture.RepoSpecPath(specFileName));
        Assert.False(spec.HasErrors, string.Join(Environment.NewLine, spec.Diagnostics.Select(d => d.Diagnostic.Message)));
        Assert.NotEmpty(spec.Layers);
        Assert.NotEmpty(spec.AllowRules);
        Assert.NotEmpty(spec.DenyRules);

        var assemblies = fixture.AssemblyDiscovery.DiscoverFromRepoRoot(fixture.GuidersPlatformRoot, fixture.BuildConfiguration);
        Assert.NotEmpty(assemblies);

        var archReport = fixture.VerifyWith("archunitnet", spec, new ArchitectureEngineOptions(assemblies, fixture.BuildConfiguration));
        Assert.True(archReport.Passed, string.Join(Environment.NewLine, archReport.Results.Where(r => !r.Passed).SelectMany(r => r.Violations.Select(v => v.Format()))));

        var roslynReport = fixture.VerifyWith("roslyn", spec, new ArchitectureEngineOptions([], fixture.BuildConfiguration, RepoRoot: fixture.GuidersPlatformRoot));
        Assert.True(roslynReport.Passed, string.Join(Environment.NewLine, roslynReport.Results.Where(r => !r.Passed).SelectMany(r => r.Violations.Select(v => v.Format()))));
    }

    [Fact]
    public void Aspec_mspec_project_passes_full_archunitnet_and_roslyn_gate()
    {
        var spec = fixture.Compiler.Compile(fixture.RepoSpecPath(Path.Combine("aspec-mspec", "aspec_mspec.asproj")));
        Assert.False(spec.HasErrors, string.Join(Environment.NewLine, spec.Diagnostics.Select(d => d.Diagnostic.Message)));
        Assert.Equal(Allowance.Deny, spec.DefaultPolicy);

        var assemblies = fixture.AssemblyDiscovery.DiscoverFromDirectory(AppContext.BaseDirectory);
        var archReport = fixture.VerifyWith("archunitnet", spec, new ArchitectureEngineOptions(assemblies, fixture.BuildConfiguration));
        Assert.True(archReport.Passed, string.Join(Environment.NewLine, archReport.Results.Where(r => !r.Passed).SelectMany(r => r.Violations.Select(v => v.Format()))));

        var slnxPath = Path.Combine(fixture.GuidersPlatformRoot, "AIGuiders.Platform.slnx");
        var roslynReport = fixture.VerifyWith("roslyn", spec, new ArchitectureEngineOptions([], fixture.BuildConfiguration, RepoRoot: fixture.GuidersPlatformRoot, SolutionPath: slnxPath));
        Assert.True(roslynReport.Passed, string.Join(Environment.NewLine, roslynReport.Results.Where(r => !r.Passed).SelectMany(r => r.Violations.Select(v => v.Format()))));
    }

    [Theory]
    [InlineData("broken-unclosed-table.as")]
    [InlineData("contradictory-invariants.as", "ARCH003", "ARCH004", "ARCH005")]
    public void Invalid_aspec_fixtures_surface_expected_diagnostics(string fixtureName, params string[] expectedCodes)
    {
        var spec = fixture.LoadFixtureSpec(fixtureName);
        Assert.True(spec.HasErrors);

        foreach (var code in expectedCodes)
            Assert.Contains(spec.Diagnostics, d => d.Diagnostic.Code?.Value == code);
    }

    [Fact]
    public void Compiler_accepts_in_memory_workspace_source_via_di()
    {
        var langPath = Path.Combine(AppContext.BaseDirectory, "specs", "architecture.lang");
        var specPath = fixture.FixturePath("pure-domain-policy.as");
        var memorySource = LanguageWorkspaceSource.inMemory([
            Tuple.Create(langPath, File.ReadAllText(langPath)),
            Tuple.Create("/virtual/inmem.as", File.ReadAllText(specPath)),
        ]);

        var compiler = new ArchitectureSpecCompiler(memorySource, langPath);
        var spec = compiler.Compile("/virtual/inmem.as");

        Assert.False(spec.HasErrors);
        Assert.Equal("pure_domain", spec.Name);
        Assert.Equal(Allowance.Deny, spec.DefaultPolicy);
    }

    [Fact]
    public void Unified_architecture_lang_parses_architecture_and_ui_modules()
    {
        var langPath = Path.Combine(AppContext.BaseDirectory, "specs", "architecture.lang");
        var alphabet = fixture.Compiler.LoadLanguage(langPath);

        Assert.Contains("layout", alphabet.ModuleKeywords);
        Assert.Contains("host", alphabet.ModuleKeywords);
        Assert.Contains("toolbar", alphabet.AnonymousBlockKeywords);
        Assert.Contains("card", alphabet.NamedBlockKeywords);

        var uiSpec = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ASpec", "ui-portal.as"));
        var interactionSpec = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ASpec", "ui-interaction.as"));

        var portalPath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Modeling", "stdlib", "archboard", "portal.as"));
        var palettePath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Modeling", "stdlib", "palettes", "arch_default.as"));
        var textsPath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Modeling", "stdlib", "texts", "arch_legend.ru.as"));
        var defaultInteractionPath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Modeling", "stdlib", "interactions", "arch_default.as"));

        var files = new[]
        {
            Tuple.Create("/virtual/portal.as", uiSpec),
            Tuple.Create("/virtual/interaction.as", interactionSpec),
            Tuple.Create("/virtual/std_portal.as", File.ReadAllText(portalPath)),
            Tuple.Create("/virtual/arch_default.as", File.ReadAllText(palettePath)),
            Tuple.Create("/virtual/arch_legend.ru.as", File.ReadAllText(textsPath)),
            Tuple.Create("/virtual/arch_default_interaction.as", File.ReadAllText(defaultInteractionPath)),
        };

        var defaultOpts = LanguageCompileOptionsModule.defaultFor(alphabet);
        var opts = new LanguageCompileOptions(false, defaultOpts.ProjectOptions, defaultOpts.Grammars);
        var res = LanguageCompiler.compileInMemory(alphabet, UnitProjectorRegistryModule.core, opts, files);
        var errs = res.Diagnostics
            .Where(d => d.Diagnostic.Severity == LanguageDiagnosticSeverity.Error)
            .Select(d => $"{d.Path}: {d.Diagnostic.Message}")
            .ToArray();
        Assert.Empty(errs);
    }

    [Fact]
    public void Layers_parse_open_lrc_language_identifiers()
    {
        var spec = fixture.LoadFixtureSpec("lang-test.as");

        Assert.False(spec.HasErrors);
        Assert.Equal("fsharp", spec.Layers.Single(l => l.Id == new LayerId("model")).Language);
        Assert.Equal("typescript", spec.Layers.Single(l => l.Id == new LayerId("web")).Language);
        Assert.Null(spec.Layers.Single(l => l.Id == new LayerId("shared")).Language);
    }

    [Fact]
    public void Policy_evaluates_layer_language_mismatch()
    {
        var spec = fixture.LoadFixtureSpec("lang-policy.as");

        var observed = new ObservedArchitecture(
            "test",
            1,
            0,
            new Dictionary<LayerId, ObservedLayerStats> { [new LayerId("model")] = new(1, 0) },
            [],
            new ObservedDependencyGraph(
                new Dictionary<string, HashSet<string>>(),
                new Dictionary<string, IReadOnlySet<LayerId>>
                {
                    ["Sample.Model"] = new HashSet<LayerId> { new("model") },
                }),
            [],
            new Dictionary<string, ObservedProjectInfo>
            {
                ["Sample.Model"] = new("Sample.Model", "csharp", "src/Sample.Model/Sample.Model.csproj"),
            });

        var report = new ArchitecturePolicy(spec).Evaluate(observed);
        Assert.False(report.Passed);
        var fail = Assert.Single(report.Results, r => !r.Passed && !r.Skipped);
        Assert.Contains("csharp (expected fsharp)", fail.Violations[0].Format());
    }

    [Fact]
    public void System_design_boundary_and_externals_compile()
    {
        var spec = fixture.LoadFixtureSpec("sd-test.as");

        Assert.False(spec.HasErrors);
        var domain = Assert.Single(spec.Layers, l => l.Id == new LayerId("domain"));
        Assert.Equal("Application Core", domain.Group);
        Assert.Equal(LayerKind.Assembly, domain.Kind);

        var fs = Assert.Single(spec.Layers, l => l.Id == new LayerId("fs"));
        Assert.Equal(LayerKind.Api, fs.Kind);
        Assert.Equal("External", fs.Group);
        Assert.Equal("external", fs.Role);
    }

    [Fact]
    public void Recursive_pipeline_and_stage_compile_and_verify_dag()
    {
        var spec = fixture.LoadFixtureSpec("pipeline-test.as");

        Assert.False(spec.HasErrors, string.Join(Environment.NewLine, spec.Diagnostics.Select(d => d.Diagnostic.Message)));
        var pipeline = Assert.Single(spec.Pipelines);
        Assert.Equal("MainPipeline", pipeline.Id);
        Assert.Equal("Main", pipeline.Title);
        Assert.Equal(3, pipeline.Nodes.Count);
        Assert.Equal(2, pipeline.Edges.Count);
        Assert.Contains(pipeline.Nodes, n => n is PipelineNode.SubPipeline sub && sub.Item.Id == "NestedCheck" && sub.Item.Edges.Count == 1);

        // Reverse dependency render -> parse in observed edges must fail pipeline_flow
        var observed = new ObservedArchitecture(
            "test",
            2,
            0,
            new Dictionary<LayerId, ObservedLayerStats>
            {
                [new LayerId("parse")] = new(1, 0),
                [new LayerId("render")] = new(1, 0),
            },
            [
                new ObservedLayerEdge(new LayerId("render"), new LayerId("parse"), ["Demo.Render"], [new ViolationWitness("Demo.Render", "Demo.Parse")]),
            ],
            new ObservedDependencyGraph(new Dictionary<string, HashSet<string>>(), new Dictionary<string, IReadOnlySet<LayerId>>()),
            []);

        var cycleSpec = fixture.LoadFixtureSpec("pipeline-cycle.as");

        var cycleReport = new ArchitecturePolicy(cycleSpec).Evaluate(observed);
        Assert.False(cycleReport.Passed);
        Assert.Contains(cycleReport.Results, r => !r.Passed && r.RuleId == "pipeline_dag Cyclic");
    }

    [Fact]
    public void Stdlib_primitives_drive_recursive_boundaries_and_pipelines()
    {
        var spec = fixture.LoadFixtureSpec("nested-boundary.as");

        Assert.False(spec.HasErrors, string.Join(Environment.NewLine, spec.Diagnostics.Select(d => d.Diagnostic.Message)));
        Assert.Contains(spec.Primitives, p => p.Primitive == "boundary" && p.Topology == PrimitiveTopology.Scope && p.Recursive);
        Assert.Contains(spec.Primitives, p => p.Primitive == "pipeline" && p.Topology == PrimitiveTopology.Dag && p.Recursive);
        Assert.Contains(spec.Primitives, p => p.Primitive == "externals" && p.Topology == PrimitiveTopology.Set && !p.Recursive);

        var core = Assert.Single(spec.Layers, l => l.Id == new LayerId("core"));
        Assert.Equal("Inner", core.Group);
    }
}
