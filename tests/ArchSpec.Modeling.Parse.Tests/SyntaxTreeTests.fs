namespace ArchSpec.Modeling.Parse.Tests

open Xunit
open ArchSpec.Modeling.Parse.Syntax

module SyntaxTreeTests =

    let private nestedTabText =
        "        section analytics as \"Analytics\" archspec \"demo-analytics.ds\"\n            section detail as \"Detail\"\n                cards\n                    events_detail\n"

    [<Fact>]
    let ``parse builds nested block nodes`` () =
        let tree = SyntaxTree.parse nestedTabText
        let blocks =
            ArchSpecAst.descendants tree.Root
            |> Seq.filter (function ArchSpecAstNode.BlockDeclaration _ -> true | _ -> false)
            |> Seq.toArray

        Assert.True(blocks.Length >= 2)
        Assert.Contains(blocks, fun node ->
            match node with
            | ArchSpecAstNode.BlockDeclaration { Opener = ArchSpecBlockOpener.Named(ArchSpecBlockKeyword.Tab, "detail") } -> true
            | _ -> false)

    [<Fact>]
    let ``parse builds card reference inside cards block`` () =
        let tree = SyntaxTree.parse nestedTabText

        Assert.Contains(
            ArchSpecAst.descendants tree.Root,
            fun node ->
                match node with
                | ArchSpecAstNode.CardReference { CardId = "events_detail" } -> true
                | _ -> false)

    [<Fact>]
    let ``findNodeAt resolves nested section line`` () =
        let tree = SyntaxTree.parse nestedTabText
        let offset = tree.Text.IndexOf("section detail")
        Assert.True(offset >= 0)

        match SyntaxTree.findNodeAt tree offset with
        | Some(ArchSpecAstNode.BlockDeclaration block) ->
            Assert.Equal(ArchSpecBlockKeyword.Tab, match block.Opener with | ArchSpecBlockOpener.Named(k, _) -> k | _ -> failwith "expected named section")
            Assert.True(block.Tokens |> Array.exists (fun token -> token.Text = "section"))
        | _ -> Assert.Fail("expected block node at nested section offset")

    [<Fact>]
    let ``classified spans match classifier projection`` () =
        let text = "// comment\nmodule dashboard demo\nend dashboard\n"
        let fromTree = text |> SyntaxTree.parse |> SyntaxTree.classifiedSpans
        let fromClassifier = ArchSpecSyntaxClassifier.classify text
        Assert.Equal<string>(fromClassifier |> Seq.map (fun s -> $"{s.Start}:{s.Length}:{s.Kind}"), fromTree |> Seq.map (fun s -> $"{s.Start}:{s.Length}:{s.Kind}"))
