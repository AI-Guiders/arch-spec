namespace ArchSpec.Modeling.Parse.Syntax

open ArchSpec.Modeling.Parse.Lexing

type SyntaxToken =
    { Kind: ArchSpecSyntaxKind
      LexKind: TokenKind
      Keyword: ArchSpecKeyword option
      Text: string
      Value: string
      Span: TextSpan }

    member this.Operator : Operator option =
        Operator.tryOfToken this.LexKind this.Text
