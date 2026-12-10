using ArchSpec.Abstractions.Query;
using ArchSpec.Execution.Compilation;
using ArchSpec.Execution.Runtime;
using ArchSpec.Execution.Parsing;
using Xunit;

namespace ArchSpec.Core.Tests;

public class DirectiveParserTests
{
    [Fact]
    public void ReadRuntimePath_returns_relative_toml_path()
    {
        const string text = """
            module dashboard t
                  import types from Fixtures.QueryRowTypes
              runtime
              manifest = "demo.toml"
              end runtime
              report
              title = "T"
              card a as "A"
              diagram number
              value = x
              end number
              data flow { fixture_src [rows] -> [rows] __diagram__ }
              end card
              end report
            end dashboard
            """;

        Assert.Equal("demo.toml", ArchSpecParser.ReadRuntimePath(text));
        var doc = ArchSpecTestRowTypes.ParseDashboard(text);
        Assert.Equal("t", doc.Id);
        Assert.Equal("T", doc.Title);
        Assert.Equal("t", ArchSpecTestRowTypes.ParseDashboard(text).Id);
    }

    [Fact]
    public void ReadRuntimePath_reads_manifest_from_runtime_block()
    {
        const string text = """
            module dashboard t
                  import types from Fixtures.QueryRowTypes
              runtime
              manifest = "legacy.toml"
              end runtime
              report
              title = "T"
              card a as "A"
              diagram number
              value = x
              end number
              data flow { fixture_src [rows] -> [rows] __diagram__ }
              end card
              end report
            end dashboard
            """;

        Assert.Equal("legacy.toml", ArchSpecParser.ReadRuntimePath(text));
    }

    [Fact]
    public void ReadSqlDialect_parses_file_directive()
    {
        const string text = """
            module dashboard t
                  import types from Fixtures.QueryRowTypes
              runtime
              manifest = "cfg.toml"
              end runtime
              configuration
              sqldialect = postgres
              end configuration
              report
              title = "T"
              card a as "A"
              diagram number
              value = x
              end number
              data flow { fixture_src [rows] -> [rows] __diagram__ }
              end card
              end report
            end dashboard
            """;

        Assert.Equal(SqlDialect.Postgres, ArchSpecParser.ReadSqlDialect(text));
        Assert.Equal(SqlDialect.Postgres, ArchSpecTestRowTypes.ParseDashboard(text).SqlDialect);
    }

}
