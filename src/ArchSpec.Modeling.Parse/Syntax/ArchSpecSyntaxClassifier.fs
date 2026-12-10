namespace ArchSpec.Modeling.Parse.Syntax

open System.Collections.Generic

module ArchSpecSyntaxClassifier =

    let classify (text: string) : IReadOnlyList<ArchSpecSyntaxSpan> =
        text |> SyntaxTree.parse |> SyntaxTree.classifiedSpans
