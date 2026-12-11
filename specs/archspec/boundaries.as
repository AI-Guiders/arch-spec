/// Внешние границы и запрещённые прямые зависимости для ArchSpec.
module architecture archspec.boundaries
namespace ArchSpec.Self.Boundaries

layers
    with
        kind = external
        group = "Boundaries"
        role = boundary
    end with

    | id        | pattern                                                              |
    | lang_spec | AIGuiders.Platform.Modeling.Language.*                               |
    | ui_extern | Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.*      |

    with
        kind = api
        group = "Boundaries"
        role = boundary
    end with

    | id    | pattern                             |
    | fs_io | System.IO.File, System.IO.Directory |
end layers
