/// Слои MSpec (Modeling & генератор языков L(Sigma) в guiders-fsharp).
module architecture aspec_mspec.layers.modeling
    namespace Guiders.Architecture.Self.Layers.Modeling

    layers
        with
            kind = assembly
            group = "MSpec (guiders-fsharp)"
            role = modeling
        end with

        | id                 | pattern                                                                                              |
        | modeling_core      | AIGuiders.Platform.Modeling.Core, AIGuiders.Platform.Modeling.Paths                                  |
        | modeling_language  | AIGuiders.Platform.Modeling.Language                                                                 |
        | modeling_parse     | AIGuiders.Platform.Modeling.Language.Parse                                                           |
        | modeling_relations | AIGuiders.Platform.Modeling.LanguageIntelligence.Relations, AIGuiders.Platform.Modeling.Notations.Bracket |
        | modeling_session   | AIGuiders.Platform.Modeling.Ide.Session, AIGuiders.Platform.Modeling.Ide.Session.Ports.DotNet        |
    end layers
end architecture
