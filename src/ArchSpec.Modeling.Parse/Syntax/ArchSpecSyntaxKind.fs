namespace ArchSpec.Modeling.Parse.Syntax

type ArchSpecSyntaxKind =
    | Comment = 0
    | ModuleHeader = 1
    | Keyword = 2
    | EndKeyword = 3
    | String = 4
    | Number = 5
    | Operator = 6
    | Identifier = 7
    | Punctuation = 8
    | Table = 9

[<CLIMutable>]
type ArchSpecSyntaxSpan =
    { Start: int
      Length: int
      Kind: ArchSpecSyntaxKind }
