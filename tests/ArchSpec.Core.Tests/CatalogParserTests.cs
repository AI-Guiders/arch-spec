using ArchSpec.Execution.Parsing;
using Xunit;

using ArchSpec.Execution.Runtime;

namespace ArchSpec.Core.Tests;

public sealed class CatalogParserTests
{
    [Fact]
    public void Parse_catalog_with_default_and_entries()
    {
        const string text = """
            module catalog demo
            
            default soak
            
            entry soak as "Dev Soak"
              archspec "demo-soak.as"
            
            entry analytics as "Analytics"
              archspec "demo-analytics.as"
            """;

        var catalog = CatalogReader.Parse(text);

        Assert.Equal("demo", catalog.Id);
        Assert.Equal("soak", catalog.DefaultEntryId);
        Assert.Equal(2, catalog.Entries.Count);
        Assert.Equal("Dev Soak", catalog.Entries[0].Title);
        Assert.Equal("demo-soak.as", catalog.Entries[0].DashspecPath);
    }

    [Fact]
    public void Parse_inline_entry_line()
    {
        const string text = """
            module catalog demo
            entry overview as "Overview" archspec "demo-soak.as"
            """;

        var catalog = CatalogReader.Parse(text);

        Assert.Equal("overview", catalog.DefaultEntryId);
        Assert.Single(catalog.Entries);
    }

    [Fact]
    public void Parse_catalog_entry_initial_tab()
    {
        const string text = """
            module catalog demo
            entry versions as "Версии ПО"
              archspec "demo-soak.as"
              section versions
            """;

        var catalog = CatalogReader.Parse(text);

        Assert.Equal("versions", catalog.Entries[0].InitialTabId.Value);
    }

    [Fact]
    public void Parse_tabular_catalog_with_groups_and_default_property()
    {
        const string text = """
            module catalog demo
            default = soak

            | id   | title    | archspec     | section  |
            | soak | Dev Soak | demo-soak.as | overview |

            group extra
              title = "Extra"

              | id        | title     | archspec          |
              | analytics | Analytics | demo-analytics.as |
            end group
            """;

        var catalog = CatalogReader.Parse(text);

        Assert.Equal("demo", catalog.Id);
        Assert.Equal("soak", catalog.DefaultEntryId);
        Assert.Equal(2, catalog.Entries.Count);
        Assert.Equal("Dev Soak", catalog.Entries[0].Title);
        Assert.Equal("overview", catalog.Entries[0].InitialTabId!.Value);
        Assert.Equal("extra", catalog.Entries[1].GroupId!.Value);
        Assert.Single(catalog.Groups!.Value);
        Assert.Equal("Extra", catalog.Groups.Value[0].Title);
    }

    [Fact]
    public void Parse_rejects_duplicate_entry_id()
    {
        const string text = """
            module catalog x
            entry a archspec "a.archspec"
            entry a archspec "b.archspec"
            """;

        Assert.Throws<ArchSpecParseException>(() => CatalogReader.Parse(text));
    }
}
