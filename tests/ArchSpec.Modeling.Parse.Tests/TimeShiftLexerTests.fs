namespace ArchSpec.Modeling.Parse.Tests

open Xunit
open ArchSpec.Modeling.Parse
open ArchSpec.Modeling.Parse.Lexing
open ArchSpec.Modeling.Parse.Syntax

module TimeShiftLexerTests =

    [<Theory>]
    [<InlineData("UTC", "UTC")>]
    [<InlineData("UTC+3", "UTC+3")>]
    [<InlineData("utc+03:30", "utc+03:30")>]
    [<InlineData("UTC-5", "UTC-5")>]
    let ``lexer emits TimeShift for utc offset literals`` (snippet, expected) =
        let tokens = ArchSpecLexer.tokenize snippet |> Seq.filter (fun t -> t.Kind <> TokenKind.Newline) |> Seq.toList
        let shift = tokens |> List.find (fun t -> t.Kind = TokenKind.TimeShift)
        Assert.Equal(expected, shift.Value)

    [<Fact>]
    let ``lexer emits IanaZone for region slash city`` () =
        let tokens =
            ArchSpecLexer.tokenize "Europe/Moscow"
            |> Seq.filter (fun t -> t.Kind <> TokenKind.Newline)
            |> Seq.toList

        let zone =
            tokens
            |> List.find (fun t -> t.Kind = TokenKind.IanaZone)

        Assert.Equal("Europe/Moscow", zone.Value)

    [<Fact>]
    let ``scalar reader accepts dotted format presets`` () =
        let reader = ParserUtilities.createReader "x_format = time.short\n"
        reader.ReadIdent() |> ignore
        reader.Expect TokenKind.Eq
        Assert.Equal("time.short", reader.ReadScalarValue())

    [<Fact>]
    let ``syntax classifier colors TimeShift as number`` () =
        let kinds =
            ArchSpecSyntaxClassifier.classify "zone = UTC+3\n"
            |> Seq.map (fun s -> s.Kind)
            |> Seq.toList

        Assert.True(List.contains ArchSpecSyntaxKind.Number kinds)
