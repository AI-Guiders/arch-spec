namespace ArchSpec.Modeling.Parse.Card

open System
open ArchSpec.Modeling.Core
open ArchSpec.Modeling.Parse.Lexing

module CardFlowInputParser =

    [<CLIMutable>]
    type ParseResult =
        { ForSlot: string option
          Input: CardFlowInput }

    let parse (reader: TokenReader) (cardId: string) =
        reader.SkipNewlines()
        let forSlot =
            if reader.TryKeyword "for" then
                let slotRef = reader.ReadIdent()
                if String.IsNullOrWhiteSpace slotRef then
                    raise (ArchSpecParseException($"Card '{cardId}': input for requires a diagram slot id."))
                Some slotRef
            else
                None

        let alias = reader.ReadIdent()

        if String.IsNullOrWhiteSpace alias then
            raise (ArchSpecParseException($"Card '{cardId}': input requires an alias name."))

        if not (reader.TryKeyword "from") then
            raise (ArchSpecParseException($"Card '{cardId}': input '{alias}' requires 'from node.port'."))

        let nodeId = reader.ReadIdent()

        if String.IsNullOrWhiteSpace nodeId then
            raise (ArchSpecParseException($"Card '{cardId}': input '{alias}' requires a flow node id before '.'."))

        reader.Expect TokenKind.Dot
        let portName = reader.ReadIdent()

        if String.IsNullOrWhiteSpace portName then
            raise (ArchSpecParseException($"Card '{cardId}': input '{alias}' requires a port name after '.'."))

        { ForSlot = forSlot
          Input =
            { Alias = alias
              NodeId = nodeId
              PortName = portName } }
