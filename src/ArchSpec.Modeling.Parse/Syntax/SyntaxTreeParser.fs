namespace ArchSpec.Modeling.Parse.Syntax

/// Back-compat alias; SSOT is <see cref="ArchSpecSurfaceSyntax"/>.
module SyntaxTreeParser =

    let parse text = ArchSpecSurfaceSyntax.parse text
