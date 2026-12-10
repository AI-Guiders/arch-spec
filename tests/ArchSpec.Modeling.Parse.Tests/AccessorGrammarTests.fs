namespace ArchSpec.Modeling.Parse.Tests

open Xunit
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse
open ArchSpec.Modeling.Parse.Lexing

module AccessorGrammarTests =

    [<Fact>]
    let ``lexer emits dot tokens inside view names`` () =
        let tokens = ArchSpecLexer.tokenize "demo.v_daily_peak"
        Assert.Equal(TokenKind.Ident, tokens.[0].Kind)
        Assert.Equal("demo", tokens.[0].Value)
        Assert.Equal(TokenKind.Dot, tokens.[1].Kind)
        Assert.Equal(TokenKind.Ident, tokens.[2].Kind)
        Assert.Equal("v_daily_peak", tokens.[2].Value)

    [<Fact>]
    let ``accessor reads multi segment names`` () =
        let reader = ParserUtilities.createReader "schema.view.name"
        let accessor = AccessorGrammar.read reader
        Assert.Equal(3, accessor.SegmentCount)
        Assert.Equal("schema.view.name", accessor.Dotted)

    [<Fact>]
    let ``accessor is left associative select chain`` () =
        let reader = ParserUtilities.createReader "a.b"
        let accessor = AccessorGrammar.read reader

        match accessor with
        | AccessorGrammar.Accessor.Select(AccessorGrammar.Accessor.Name "a", "b") -> ()
        | _ -> Assert.Fail("expected Name 'a' . 'b'")

