/// Целевая архитектура слоёв Guiders Platform (GUIDERS-ADR-0001 / GUIDERS-FSHARP-ADR-0002 / GUIDERS-ADR-0058 / GUIDERS-ADR-0064).
/// Этот файл — единый источник истины и для схемы архитектуры, и для проверок ArchUnitNET / Roslyn.
module architecture platform_layers
namespace Guiders.Platform.Architecture

layers
    with
        kind = assembly
    end with

    | id            | pattern |
    | modeling      | AIGuiders.Platform.Modeling.* |
    | notations     | AIGuiders.Platform.Notations.* |
    | ir            | AIGuiders.Platform.IntermediateRepresentation.* |
    | authoring     | AIGuiders.Platform.Authoring.Core, AIGuiders.Platform.Authoring.Command.*, AIGuiders.Platform.Authoring.Deck, AIGuiders.Platform.Authoring.Conformance, AIGuiders.Platform.Authoring.Emit.Abstractions, AIGuiders.Platform.Authoring.Sat.Abstractions |
    | authoring_sat | AIGuiders.Platform.Authoring.Sat.Adr, AIGuiders.Platform.Authoring.Sat.Config, AIGuiders.Platform.Authoring.Sat.IdeSession |
    | execution     | AIGuiders.Platform.Execution.* |

    | id        | kind     | pattern |
    | ui_extern | external | Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.* |
    | fs_io     | api      | System.IO.File, System.IO.Directory |
end layers

/// Разрешённая топология зависимостей (из неё же строится визуальная схема)
allow
    execution -> modeling
    execution -> notations
    execution -> ir
    execution -> authoring
    authoring -> modeling
    authoring -> notations
    authoring -> ir
    authoring_sat -> authoring
    authoring_sat -> execution
    authoring_sat -> modeling
    notations -> modeling
    notations -> ir
    ir -> modeling
    ir -> notations
end allow

/// Явные барьеры слоёв и запрет UI/IO протечек
deny
    modeling -> execution
    modeling -> authoring
    modeling -> authoring_sat
    modeling -> ir
    modeling -> ui_extern
    modeling -> fs_io
    notations -> execution
    ir -> execution
    ir -> authoring
    ir -> fs_io
    authoring -> execution
    execution -> ui_extern
end deny

invariants
    default = allow
    no_cycles = [modeling, notations, ir, authoring, authoring_sat, execution]
end invariants

end architecture
