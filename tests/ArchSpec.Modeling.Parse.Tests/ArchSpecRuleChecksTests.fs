namespace ArchSpec.Modeling.Parse.Tests

open Xunit
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse
open ArchSpec.Modeling.Parse.Document
open ArchSpec.Modeling.Parse.Syntax

module ArchSpecRuleChecksTests =

    let private codesOf (text: string) =
        ArchSpecRuleChecks.findings (ArchSpecSurfaceSyntax.parse text).Root
        |> List.map (fun finding -> ArchSpecRules.code finding.Rule)

    [<Fact>]
    let ``balanced module has no rule findings`` () =
        Assert.Empty(codesOf "module host h\nend host\n")

    [<Fact>]
    let ``extra end block is DS001`` () =
        Assert.Contains("DS001", codesOf "module host h\nend host\nend host\n")

    [<Fact>]
    let ``end of another kind is DS002`` () =
        Assert.Contains("DS002", codesOf "module host h\nconfiguration\nend presentation\nend configuration\nend host\n")

    [<Fact>]
    let ``unclosed block is DS004`` () =
        Assert.Contains("DS004", codesOf "module host h\nconfiguration\n  language = \"ru-RU\"\n")

    [<Fact>]
    let ``import after code is DS008`` () =
        Assert.Contains("DS008", codesOf "module host h\nconfiguration\nend configuration\nimport layouts from Demo.Layouts\nend host\n")

    [<Fact>]
    let ``parse failure becomes DS009 diagnostic`` () =
        let diagnostics =
            ArchSpecCompiler.diagnose "module dashboard d\nnot_a_keyword here\nend dashboard\n" None ArchSpecParseOptions.defaultOptions

        Assert.True(diagnostics |> List.exists (fun d -> d.Code = Some "DS009"))
