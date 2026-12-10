/// Внешние границы и запрещённые системные API.
module architecture aspec_mspec.boundaries
    namespace Guiders.Architecture.Self.Boundaries

    layers
        with
            group = Boundaries
            role = boundary
        end with

        | id        | kind     | pattern                                                         |
        | ui_extern | external | Microsoft.AspNetCore.Components.*, Avalonia.*, System.Windows.* |
        | fs_io     | api      | System.IO.File, System.IO.Directory                             |
    end layers
end architecture
