using ArchSpec.Architecture;
using Xunit;

namespace ArchSpec.Architecture.Tests;

public sealed class AspecWorkflowTests(ArchitectureOracleFixture fixture)
    : IClassFixture<ArchitectureOracleFixture>
{
    [Fact]
    public void Aspec_reverse_generates_valid_multi_file_asproj_that_compiles_cleanly()
    {
        var projects = new[]
        {
            new ReverseProjectItem("Sample.Core.Identity", "src/Sample.Core.Identity/Sample.Core.Identity.csproj"),
            new ReverseProjectItem("Sample.Execution.Host", "src/Sample.Execution.Host/Sample.Execution.Host.csproj"),
            new ReverseProjectItem("Sample.Tests", "tests/Sample.Tests/Sample.Tests.csproj"),
        };
        var edges = new[]
        {
            new ReverseProjectEdge("Sample.Execution.Host", "Sample.Core.Identity"),
            new ReverseProjectEdge("Sample.Tests", "Sample.Execution.Host"),
        };

        var alphabet = fixture.Compiler.LoadLanguage();
        var plan = fixture.ReversePlanner.BuildFromSolution(alphabet, "sample_app", "Sample.Arch", projects, edges);
        Assert.Contains(plan.Files, f => f.RelativePath == "sample_app.asproj");
        Assert.Contains(plan.Files, f => f.RelativePath == "topology.as");
        Assert.Contains(plan.Files, f => f.RelativePath == "boundaries.as");
        Assert.Contains(plan.Files, f => f.RelativePath.StartsWith("layers/", StringComparison.Ordinal));

        var tmpDir = Path.Combine(Path.GetTempPath(), "aspec-reverse-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var f in plan.Files)
            {
                var full = Path.Combine(tmpDir, f.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, f.Content);
            }

            var asproj = Path.Combine(tmpDir, "sample_app.asproj");
            var spec = fixture.Compiler.CompileProject(asproj);
            Assert.False(spec.HasErrors, string.Join(Environment.NewLine, spec.Diagnostics.Select(d => d.Diagnostic.Message)));
            Assert.Contains(spec.Layers, l => l.Id == new LayerId("core_identity"));
            Assert.Contains(spec.Layers, l => l.Id == new LayerId("execution_host"));
            Assert.Contains(spec.AllowRules, r => r.From == new LayerId("execution_host") && r.To == new LayerId("core_identity"));
            Assert.DoesNotContain(spec.Layers, l => l.Id.Value.Contains("tests", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(tmpDir))
                Directory.Delete(tmpDir, recursive: true);
        }
    }

    [Fact]
    public void Aspec_scaffold_generates_slnx_and_projects_that_verify_cleanly_under_roslyn()
    {
        var spec = fixture.LoadFixtureSpec("greenfield-scaffold.as");
        Assert.False(spec.HasErrors);

        var plan = fixture.ScaffoldPlanner.BuildFromSpec(spec, new ScaffoldOptions("GreenfieldApp", "net11.0"));
        var tmpDir = Path.Combine(Path.GetTempPath(), "aspec-scaffold-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var summary = fixture.ScaffoldExecutor.Execute(plan, tmpDir);
            Assert.True(File.Exists(summary.SolutionPath));
            Assert.Equal(2, summary.ProjectsCreated);
            Assert.Equal(1, summary.ReferencesAdded);

            var report = fixture.VerifyWith(
                "roslyn",
                spec,
                new ArchitectureEngineOptions([], RepoRoot: tmpDir, SolutionPath: summary.SolutionPath));

            Assert.True(report.Passed, string.Join(Environment.NewLine, report.Results.Where(r => !r.Passed).SelectMany(r => r.Violations.Select(v => v.Format()))));
            Assert.Equal(2, report.LoadedAssemblyCount);
        }
        finally
        {
            if (Directory.Exists(tmpDir))
                Directory.Delete(tmpDir, recursive: true);
        }
    }

    [Fact]
    public void Graph_split_writes_overview_and_per_layer_mmd_files()
    {
        var specPath = fixture.RepoSpecPath(Path.Combine("aspec-mspec", "aspec_mspec.asproj"));
        var tmpDir = Path.Combine(Path.GetTempPath(), "aspec-split-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var code = fixture.App.Run(["graph", "--spec", specPath, "--split", "--out", tmpDir]);
            Assert.Equal(0, code);

            var overview = Path.Combine(tmpDir, "overview.mmd");
            var archCoreSlice = Path.Combine(tmpDir, "layers", "arch_core.mmd");
            Assert.True(File.Exists(overview));
            Assert.True(File.Exists(archCoreSlice));

            var sliceText = File.ReadAllText(archCoreSlice);
            Assert.Contains("layout: elk", sliceText);
            Assert.Contains("arch_core", sliceText);
            Assert.DoesNotContain("ide_session", sliceText);
        }
        finally
        {
            if (Directory.Exists(tmpDir))
                Directory.Delete(tmpDir, recursive: true);
        }
    }
}
