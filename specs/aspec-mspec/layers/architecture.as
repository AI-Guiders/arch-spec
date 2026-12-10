/// Слои ASpec (ArchitectureOracle + движки + рендер + сессия IDE).
module architecture aspec_mspec.layers.architecture
    namespace Guiders.Architecture.Self.Layers.Architecture

    layers
        with
            kind = assembly
        end with

        | id                   | group               | role      | pattern                                                                                                     |
        | ide_session          | "Ide & Relations"   | execution | AIGuiders.Platform.Execution.Ide.Session, AIGuiders.Platform.Execution.Ide.Session.Sources                  |
        | relations_exec       | "Ide & Relations"   | execution | AIGuiders.Platform.Execution.LanguageIntelligence.Relations, AIGuiders.Platform.Execution.Language.CSharp.Relations |
        | arch_core            | "ASpec"             | contract  | AIGuiders.Platform.Execution.Architecture, ArchSpec.Architecture                                            |
        | arch_render          | "ASpec"             | plugin    | AIGuiders.Platform.Execution.Architecture.Render, ArchSpec.Architecture.Render                              |
        | arch_engine_archunit | "ASpec"             | plugin    | AIGuiders.Platform.Execution.Architecture.Engines.ArchUnitNet, ArchSpec.Plugin.Engine.ArchUnitNet           |
        | arch_engine_roslyn   | "ASpec"             | plugin    | AIGuiders.Platform.Execution.Architecture.Engines.Roslyn, ArchSpec.Plugin.Engine.Roslyn                     |
        | arch_cli             | "CLI (Entry)"       | surface   | architecture-oracle, asc, ArchSpec.Architecture.Composition                                                 |
    end layers
end architecture
