using Xunit;

using ArchSpec.Execution.Runtime;

namespace ArchSpec.Core.Tests;

public class ArchSpecTestRowTypesTests
{
    [Fact]
    public void Parse_source_requires_explicit_ports()
    {
        var dir = Path.Combine(Path.GetTempPath(), "archspec-src-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        ArchSpecTestRowTypes.SeedFixtureTypesDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "broken.ds"), """
            module flow broken
            namespace BrokenRows

            source s {
              use provider infer
              from view dbo.t
            }
            end flow
            """);

        var ex = Assert.Throws<ArchSpecParseException>(() => ArchSpecTestRowTypes.ParseDashboard(
            """
            module dashboard t
                  import types from Fixtures.QueryRowTypes
                  import flows from BrokenRows as broken_flow
              connect
              use flow broken_flow
              end connect
              report
              title = "T"
              card x as "X"
              diagram bar
              x = a
              y = value
              end bar
              data flow { s [rows] -> [rows] __diagram__ }
              end card
              end report
            end dashboard
            """,
            dir));

        Assert.Contains("ports", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
