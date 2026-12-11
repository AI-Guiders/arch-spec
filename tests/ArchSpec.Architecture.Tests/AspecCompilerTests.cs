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
        var spec = fixture.Compiler.CompileFile(fixture.RepoSpecPath(specFileName));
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
        var spec = fixture.Compiler.CompileFile(fixture.RepoSpecPath(Path.Combine("aspec-mspec", "aspec_mspec.asproj")));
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
        var spec = compiler.CompileFile("/virtual/inmem.as");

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

        var uiSpec = """
            module archboard arch_portal
            namespace ArchSpec.Portal

            title = "ArchSpec"
            toolbar
              [ focus_layer color_by ]
            end toolbar
            filters
              | id          | bind  | column  | label     | widget   |
              | focus_layer | field | layer   | Layer     | combobox |
              | color_by    | field | colorby | Color by  | combobox |
            end filters

            layout
              [ arch_graph ]
            end layout

            card arch_graph as "Graph"
              on click
                | source | set           |
                | row    | focus_layer=y |
              end click
              diagram mermaid
                value = scene
              end mermaid
            end card
            """;

        var interactionSpec = """
            module interaction arch_default
            namespace ArchSpec.Std.Interactions

            notation = auto

            | trigger | target | action      |
            | <Esc>   | canvas | clear_focus |
            | LMB     | node   | focus       |
            | <C-LMB> | node   | select_add  |
            """;

        var portalPath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Architecture", "stdlib", "archboard", "portal.as"));
        var palettePath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Architecture", "stdlib", "palettes", "arch_default.as"));
        var textsPath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Architecture", "stdlib", "texts", "arch_legend.ru.as"));
        var defaultInteractionPath = Path.GetFullPath(Path.Combine(fixture.RepoRoot, "src", "ArchSpec.Architecture", "stdlib", "interactions", "arch_default.as"));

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
}
