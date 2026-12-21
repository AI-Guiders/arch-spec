/// Внешнее окружение и запрещённые прямые зависимости для ArchSpec.
module architecture archspec.external
namespace ArchSpec.Self.External

externals
    with
        role = external
    end with

    | id        | kind     | pattern                                                         |
    | lang_spec | external | AIGuiders.Platform.Modeling.Language.*                          |
    | ui_extern | external | Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.* |
    | fs_io     | api      | System.IO.File, System.IO.Directory                             |
end externals
