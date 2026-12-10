using ArchSpec.Execution.Authoring;
using AIGuiders.Platform.Authoring.Core;
using Xunit;

namespace ArchSpec.Core.Tests;

public sealed class ArchSpecProjectTests
{
    [Fact]
    public void Open_expands_logical_import_graph()
    {
        var workspace = Path.Combine(Path.GetTempPath(), "archspec-project-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(workspace, "diagrams"));
        try
        {
            File.WriteAllText(Path.Combine(workspace, "diagrams", "util.dashdiagram"), """
                module diagram util
                bar
                  category = app_name
                  value = utilization_pct
                end bar
                """);

            File.WriteAllText(Path.Combine(workspace, "main.archspec"), """
                module dashboard t
                  import types from Fixtures.QueryRowTypes
                  import "diagrams/util.dashdiagram"
                  report
                  title = "T"
                  card c as "C"
                  diagram util
                  data flow { fixture_src [rows] -> [rows] __diagram__ }
                  end card
                  end report
                end dashboard
                """);

            var archspec = Path.Combine(workspace, "main.archspec");
            var result = ArchSpecProject.Open(workspace, archspec);

            Assert.Empty(result.Diagnostics);
            Assert.NotNull(result.Project);
            Assert.True(result.Project!.Documents.Count >= 2);
            Assert.Contains(
                result.Project.Documents,
                d => d.Ref.Kind == AuthoringDocumentKind.LogicalFile
                    && d.Ref.Path.Contains("diagrams/util", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(workspace, recursive: true);
        }
    }

    [Fact]
    public void Parse_accepts_namespace_import_of_diagram_unit()
    {
        var dir = Path.Combine(Path.GetTempPath(), "archspec-import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "diagrams"));
        try
        {
            File.WriteAllText(Path.Combine(dir, "diagrams", "activity.ds"), """
                module diagram activity
                namespace Diagrams

                bar
                  category = app_name
                  value = utilization_pct
                end bar
                """);

            var doc = ArchSpecTestRowTypes.ParseDashboard("""
                module dashboard t
                  import types from Fixtures.QueryRowTypes
                  import diagrams from Diagrams
                  report
                  title = "T"
                  card c as "C"
                  diagram activity
                  data flow { fixture_src [rows] -> [rows] __diagram__ }
                  end card
                  end report
                end dashboard
                """, dir);

            Assert.Single(doc.Cards);
            Assert.Equal("bar", doc.Cards[0].Diagram.Kind);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
