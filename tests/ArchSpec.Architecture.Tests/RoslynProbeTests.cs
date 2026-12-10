using ArchSpec.Architecture;
using ArchSpec.Architecture.Engines.Roslyn;
using ArchSpec.Architecture.Render;
using AIGuiders.Platform.Execution.Language.CSharp.Relations;
using AIGuiders.Platform.Execution.LanguageIntelligence.Relations;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class RoslynProbeTests(ArchitectureOracleFixture fixture)
    : IClassFixture<ArchitectureOracleFixture>
{
    [Fact]
    public void Roslyn_engine_emits_resolvable_code_edit_anchors_and_dark_cockpit_scene()
    {
        var spec = fixture.LoadFixtureSpec("roslyn-probe.as");
        Assert.False(spec.HasErrors);

        var execProject = new RoslynSourceProject(
            AssemblyName: "Probe.Execution.Worker",
            RootNamespace: "Probe.Execution",
            ProjectPath: "Probe.Execution.Worker.csproj",
            ProjectReferences: [],
            PackageReferences: [],
            Sources:
            [
                new RoslynSourceFile(
                    "Worker.cs",
                    """
                    namespace Probe.Execution;
                    public sealed class Worker { public int Run() => 42; }
                    """)
            ],
            MetadataReferencePaths: []);

        var modelingCleanUsing = new RoslynSourceProject(
            AssemblyName: "Probe.Modeling.Pure",
            RootNamespace: "Probe.Modeling",
            ProjectPath: "Probe.Modeling.Pure.csproj",
            ProjectReferences: ["Probe.Execution.Worker"],
            PackageReferences: [],
            Sources:
            [
                new RoslynSourceFile(
                    "ModelProbe.cs",
                    """
                    using System.IO;
                    using Probe.Execution;
                    namespace Probe.Modeling;
                    public sealed class ModelProbe
                    {
                        public bool Check() => File.Exists("a");
                        public int Bad() => new Worker().Run();
                    }
                    """)
            ],
            MetadataReferencePaths: []);

        var observed = fixture.RoslynEngine.Observe(
            spec.Layers,
            new ArchitectureEngineOptions([]),
            [execProject, modelingCleanUsing]);
        var policy = new ArchitecturePolicy(spec);
        var report = policy.Evaluate(observed);

        Assert.False(report.Passed);

        var fsRule = Assert.Single(report.Results, r => r.RuleId == "deny modeling -> fs_io");
        Assert.False(fsRule.Passed);
        var fsWitness = Assert.Single(fsRule.Violations, v => v.TargetSymbol.Contains("System.IO.File", StringComparison.Ordinal) && v.CodeEditAnchor is not null);
        Assert.DoesNotContain(fsRule.Violations, v => v.FormatAnchor().Contains("using System.IO", StringComparison.Ordinal));

        var directResolved = CSharpBracketAnchorResolve.TryResolve(
            "ModelProbe.cs",
            modelingCleanUsing.Sources[0].Text,
            fsWitness.CodeEditAnchor!,
            out var directRange,
            out var directDetail);
        Assert.True(directResolved, $"Failed to resolve typed CodeEditAnchor: {directDetail}");
        Assert.Equal(6, directRange.LineStart);

        var anchorText = fsWitness.FormatAnchor();
        var parsedSpec = RelationSpecWireBoundary.TryParseKindSpec(anchorText);
        Assert.NotNull(parsedSpec);
        var wireResolved = CSharpBracketAnchorResolve.TryResolve(
            "ModelProbe.cs",
            modelingCleanUsing.Sources[0].Text,
            parsedSpec!,
            out var wireRange,
            out var wireDetail);
        Assert.True(wireResolved, $"Failed to resolve wire '{anchorText}': {wireDetail}");
        Assert.Equal(6, wireRange.LineStart);

        var layerRule = Assert.Single(report.Results, r => r.RuleId == "deny modeling -> execution");
        Assert.False(layerRule.Passed);
        Assert.Contains(layerRule.Violations, v => v.FormatAnchor().Contains("Member:Bad", StringComparison.Ordinal));

        var darkScene = policy.BuildActualScene(observed, includeAllowed: false);
        var darkElk = fixture.RenderPipeline.Render(darkScene, RenderFormat.Elk).Text;
        var darkAbeta = fixture.RenderPipeline.Render(darkScene, RenderFormat.ArchitectureBeta).Text;

        Assert.Contains("layout: elk", darkElk);
        Assert.Contains("DENIED", darkElk);
        Assert.Contains("1 proj", darkElk);
        Assert.Contains("architecture-beta", darkAbeta);
        Assert.Contains("service modeling", darkAbeta);
    }

    [Fact]
    public void Roslyn_engine_detects_cross_project_cycles_and_default_deny()
    {
        var spec = fixture.LoadFixtureSpec("roslyn-cycles-default-deny.as");
        Assert.False(spec.HasErrors);

        var projA = new RoslynSourceProject(
            "Alpha.Core",
            "Alpha.Core",
            "Alpha.Core.csproj",
            ["Beta.Core"],
            [],
            [new RoslynSourceFile("A.cs", "namespace Alpha.Core; public sealed class A {}")],
            []);

        var projB = new RoslynSourceProject(
            "Beta.Core",
            "Beta.Core",
            "Beta.Core.csproj",
            ["Alpha.Core"],
            [],
            [new RoslynSourceFile("B.cs", "namespace Beta.Core; public sealed class B {}")],
            []);

        var observed = fixture.RoslynEngine.Observe(spec.Layers, new ArchitectureEngineOptions([]), [projA, projB]);
        var report = new ArchitecturePolicy(spec).Evaluate(observed);

        Assert.False(report.Passed);
        Assert.Contains(report.Results, r => !r.Passed && r.RuleId == "no_cycles" && r.Violations.Any(v => v.TargetSymbol.Contains("Alpha.Core", StringComparison.Ordinal)));
        Assert.Contains(report.Results, r => !r.Passed && r.RuleId.StartsWith("default_deny", StringComparison.Ordinal));
    }

    [Fact]
    public void Roslyn_engine_catches_real_fs_io_calls_in_execution()
    {
        var spec = fixture.LoadFixtureSpec("exec-fs-probe.as");
        Assert.False(spec.HasErrors);

        var report = fixture.VerifyWith(
            "roslyn",
            spec,
            new ArchitectureEngineOptions([], fixture.BuildConfiguration, RepoRoot: fixture.GuidersPlatformRoot));

        Assert.False(report.Passed);
        var fsRule = Assert.Single(report.Results, r => r.RuleId == "deny execution -> fs_io");
        Assert.False(fsRule.Passed);
        Assert.Contains(fsRule.Violations, v => v.CodeEditAnchor is not null && v.FormatAnchor().Contains("[Kind:CodeEdit; File:", StringComparison.Ordinal));
    }
}
