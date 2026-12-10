using ArchSpec.Execution.Parsing;
using Xunit;

namespace ArchSpec.Core.Tests;

public class DocumentModuleParserTests
{
    [Fact]
    public void Parse_block_tab_module_with_standalone_filters_and_diagram_ref()
    {
        var dir = Path.Combine(Path.GetTempPath(), "archspec-block-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "diagrams"));
        try
        {
            File.WriteAllText(Path.Combine(dir, "diagrams", "x.as"), """
                module diagram x
                    namespace Test.Diagrams
                
                number
                  value = n
                end number
                """);

            File.WriteAllText(Path.Combine(dir, "demo-apps.as"), """
                module palette demo_apps
                    namespace Test.Palettes

                palette
                  default = "#94a3b8"
                end palette
                """);

            const string text = """
                module section t
                  import diagrams from Test.Diagrams
                  import palettes from Test.Palettes
                  runtime
                  manifest = "cfg.toml"
                  end runtime
                  configuration
                  sqldialect = tsql
                  end configuration
                  connect
                  use palette demo_apps
                  end connect
                  report
                  title = "Tab title"
                  standalone
                  filter app
                    bind field
                      column = dbo.apps.name
                    end bind
                    show
                      label = "App"
                    end show
                  end filter
                  toolbar app
                  end standalone
                  card c as "C"
                  diagram x
                  data flow { fixture_src [rows] -> [rows] __diagram__ }
                  bind
                    app
                  end bind
                  end card
                  end report
                end section
                """;

            var doc = ArchSpecTestRowTypes.ParseDashboard(text, dir);

            Assert.Equal("t", doc.Id);
            Assert.Equal("Tab title", doc.Title);
            Assert.Null(doc.ConnectorId);
            Assert.Equal("demo_apps", doc.ColorPalette);
            Assert.Equal("number", doc.Cards[0].Diagram.Kind);
            Assert.Equal("cfg.toml", ArchSpecParser.ReadRuntimePath(text));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
