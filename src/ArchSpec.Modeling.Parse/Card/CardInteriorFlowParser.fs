namespace ArchSpec.Modeling.Parse.Card

open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.DataFlow
open ArchSpec.Modeling.Parse.Lexing

module CardInteriorFlowParser =

    let createBuilder () = FlowGraphSections.Builder()

    let tryAddQualifiedBlock (reader: TokenReader) (builder: FlowGraphSections.Builder) (cardId: string) =
        QualifiedFlowBlockParser.tryParseAndAdd
            reader
            builder
            FlowGraphKindRegistry.FlowGraphScope.CardInterior
            $"Card '{cardId}'"

    let toDefinition (builder: FlowGraphSections.Builder) : CardInteriorFlowDefinition option =
        builder.ToSections() |> Option.map (fun sections -> { Sections = sections })
