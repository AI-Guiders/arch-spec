/// Архитектурная спека самого ArchitectureOracle (догфудинг GUIDERS-ADR-0070 / 0071).
module architecture architecture_oracle_self
namespace Guiders.Platform.Architecture.Self

layers
    with
        kind = assembly
    end with

    | id                   | pattern                                                       |
    | arch_core            | AIGuiders.Platform.Execution.Architecture                     |
    | arch_render          | AIGuiders.Platform.Execution.Architecture.Render              |
    | arch_engine_archunit | AIGuiders.Platform.Execution.Architecture.Engines.ArchUnitNet |
    | arch_engine_roslyn   | AIGuiders.Platform.Execution.Architecture.Engines.Roslyn      |

    | id        | kind     | pattern                                                         |
    | ui_extern | external | Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.* |
    | fs_io     | api      | System.IO.File, System.IO.Directory                             |
end layers

/// Единственно допустимые зависимости: плагины и рендер знают только о ядре
allow
    arch_render -> arch_core
    arch_engine_archunit -> arch_core
    arch_engine_roslyn -> arch_core
end allow

/// Явные внешние барьеры (остальные внутренние рёбра закрыты политикой default = deny)
deny
    arch_core -> fs_io
    arch_core -> ui_extern
    arch_render -> fs_io
    arch_render -> ui_extern
    arch_engine_archunit -> fs_io
    arch_engine_archunit -> ui_extern
    arch_engine_roslyn -> fs_io
    arch_engine_roslyn -> ui_extern
end deny

invariants
    default = deny
    no_cycles = [arch_core, arch_render, arch_engine_archunit, arch_engine_roslyn]
end invariants

end architecture
