namespace ArchSpec.Modeling.Parse.Tests

open Xunit
open ArchSpec.Modeling.Parse.Syntax

module SyntaxClassifierTests =

    [<Fact>]
    let ``section archspec module keeps nested section and cards as keywords`` () =
        let text =
            "        section analytics as \"Analytics\" archspec \"demo-analytics.ds\"\n            section detail as \"Detail\"\n                cards\n                    events_detail\n"

        let kinds = ArchSpecSyntaxClassifier.classify text |> Seq.map (fun s -> s.Kind) |> Seq.toList
        let keywordCount = kinds |> List.filter ((=) ArchSpecSyntaxKind.Keyword) |> List.length
        Assert.True(keywordCount >= 6)
        Assert.True(List.contains ArchSpecSyntaxKind.String kinds)

    [<Fact>]
    let ``comments are classified`` () =
        let text = "// comment\nmodule dashboard demo\nend dashboard\n"
        let kinds = ArchSpecSyntaxClassifier.classify text |> Seq.map (fun s -> s.Kind) |> Seq.toList
        Assert.True(List.contains ArchSpecSyntaxKind.Comment kinds)
        Assert.True(List.contains ArchSpecSyntaxKind.ModuleHeader kinds)
        Assert.True(List.contains ArchSpecSyntaxKind.EndKeyword kinds)

    [<Fact>]
    let ``incomplete edit characters do not crash classify`` () =
        for text in [ "."; "/"; "//"; ".foo" ] do
            let spans = ArchSpecSyntaxClassifier.classify text
            Assert.NotEmpty(spans)
