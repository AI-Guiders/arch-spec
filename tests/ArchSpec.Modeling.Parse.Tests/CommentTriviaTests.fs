namespace ArchSpec.Modeling.Parse.Tests

open Xunit
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Syntax

module CommentTriviaTests =

    let private moduleMembers (text: string) =
        let root = (ArchSpecSurfaceSyntax.parse text).Root

        let moduleNode =
            ArchSpecAst.members root
            |> Array.find (fun node ->
                match node with
                | ArchSpecAstNode.ModuleDeclaration _ -> true
                | _ -> false)

        ArchSpecAst.members moduleNode

    [<Fact>]
    let ``comment-only line inside a module is kept as a trivia line`` () =
        let members = moduleMembers "module dashboard d\n  // note\n  title = \"x\"\nend dashboard\n"

        Assert.Equal(3, members.Length)
        Assert.True(ArchSpecAst.isTrivia members.[0])
        Assert.False(ArchSpecAst.isTrivia members.[1])

    [<Fact>]
    let ``comment before import in module header is not code`` () =
        let codes =
            ArchSpecRuleChecks.findings (ArchSpecSurfaceSyntax.parse "module host h\n  // note\n  import layouts from X\nend host\n").Root
            |> List.map (fun finding -> ArchSpecRules.code finding.Rule)

        Assert.DoesNotContain("DS008", codes)

    [<Fact>]
    let ``comment-only lines produce no rule findings`` () =
        let findings =
            ArchSpecRuleChecks.findings (ArchSpecSurfaceSyntax.parse "// top\nmodule host h\n  // note\nend host\n").Root

        Assert.Empty(findings)