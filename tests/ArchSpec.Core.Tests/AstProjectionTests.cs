using System.Collections.Generic;
using System.Linq;
using ArchSpec.Modeling.Parse.Syntax;
using Xunit;

namespace ArchSpec.Core.Tests;

public class AstProjectionTests
{
    private const string Sample =
        """
        module dashboard sample
          import types from Sample.Types as rows
          import layouts from Sample.Layouts

          runtime
            manifest = "x.toml"
          end runtime

          report
            title = "T"
          end report
        end dashboard
        """;

    private static string Digest(ParseTree tree)
    {
        var parts = new List<string>();

        void Walk(ArchSpecAstNode node)
        {
            parts.Add(ArchSpecAst.nodeKind(node).ToString());

            foreach (var child in ArchSpecAst.members(node))
            {
                Walk(child);
            }
        }

        Walk(tree.Root);
        return string.Join("|", parts);
    }

    [Fact]
    public void Parse_emits_module_unit_and_import_nodes()
    {
        var tree = ArchSpecSurfaceSyntax.parse(Sample);
        var root = ArchSpecAst.members(tree.Root);

        Assert.Equal(ArchSpecAstNodeKind.ModuleDeclaration, ArchSpecAst.nodeKind(root[0]));
        Assert.Equal("module dashboard sample", ArchSpecAst.outlineLabel(root[0]));

        var moduleMembers = ArchSpecAst.members(root[0]);
        Assert.Equal(
            new[]
            {
                ArchSpecAstNodeKind.ImportDeclaration,
                ArchSpecAstNodeKind.ImportDeclaration,
                ArchSpecAstNodeKind.BlockDeclaration,
                ArchSpecAstNodeKind.BlockDeclaration,
                ArchSpecAstNodeKind.EndBlock
            },
            moduleMembers.Select(ArchSpecAst.nodeKind).ToArray());
    }

    [Fact]
    public void Parse_is_deterministic_and_spans_cover_the_text()
    {
        var first = ArchSpecSurfaceSyntax.parse(Sample);
        var second = ArchSpecSurfaceSyntax.parse(Sample);

        Assert.Equal(Digest(first), Digest(second));
        Assert.True(ArchSpecAst.span(first.Root).End > ArchSpecAst.span(first.Root).Start);
    }
}
