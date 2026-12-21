/// Архитектура ядра ArchSpec (ADR-0048 / ADR-0051).
module architecture archspec.core
namespace ArchSpec.Self.Core

boundary core_and_modeling as "Core & Modeling"
    layers
        with
            kind = assembly
        end with

        | id           | role      | language | pattern                                  |
        | abstractions | contract  | csharp   | ArchSpec.Abstractions                    |
        | modeling     | modeling  | fsharp   | ArchSpec.Modeling                        |
        | execution    | execution | csharp   | ArchSpec.Architecture.Composition        |
    end layers
end boundary

boundary ui_and_surface as "UI & Surface"
    layers
        with
            kind = assembly
            language = csharp
        end with

        | id             | role          | pattern                                      |
        | ui_core        | visualization | ArchSpec.Visualization, ArchSpec.Composition |
        | surface_blazor | surface       | ArchSpec.Surface.Blazor                      |
        | host           | surface       | ArchSpec.Host                                |
        | cli            | surface       | asc                                          |

        with
            kind = assembly
            language = fsharp
        end with

        | id      | role    | pattern                              |
        | testing | surface | ArchSpec.Testing, ArchSpec.Testing.* |
    end layers
end boundary

allow
    modeling -> abstractions
    modeling -> lang_spec

    execution -> abstractions
    execution -> modeling
    execution -> lang_spec
    execution -> fs_io

    ui_core -> abstractions
    ui_core -> modeling
    ui_core -> ui_extern
    ui_core -> fs_io

    surface_blazor -> abstractions
    surface_blazor -> modeling
    surface_blazor -> execution
    surface_blazor -> ui_core
    surface_blazor -> ui_extern

    host -> abstractions
    host -> execution
    host -> ui_core
    host -> surface_blazor
    host -> ui_extern
    host -> fs_io

    cli -> abstractions
    cli -> modeling
    cli -> execution
    cli -> ui_core
    cli -> fs_io

    testing -> abstractions
    testing -> modeling
    testing -> execution
    testing -> lang_spec
    testing -> fs_io
end allow

deny
    modeling -> execution
    modeling -> ui_core
    modeling -> surface_blazor
    modeling -> ui_extern
    modeling -> fs_io

    execution -> surface_blazor
    execution -> ui_extern

    host -> modeling
    host -> lang_spec
end deny

guards
    with
        scope = host
    end with

    | id                         | kind   | target                                                              |
    | no_multiline_string_host   | syntax | MultiLineRawStringLiteralToken                                      |
    | no_roslyn_in_host          | api    | Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree, Microsoft.CodeAnalysis.Compilation |
end guards
