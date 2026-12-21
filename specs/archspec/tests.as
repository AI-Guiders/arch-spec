/// Архитектура и правила тестового контура ArchSpec.
module architecture archspec.tests
namespace ArchSpec.Self.Tests

layers
    with
        kind = assembly
        group = "Tests"
        role = surface
        language = csharp
    end with

    | id         | pattern                     |
    | arch_tests | ArchSpec.Architecture.Tests |
end layers

allow
    arch_tests -> abstractions
    arch_tests -> modeling
    arch_tests -> execution
    arch_tests -> ui_core
    arch_tests -> render_pipeline
    arch_tests -> engine_plugins
    arch_tests -> viz_plugins
    arch_tests -> navigation_plugins
    arch_tests -> portal_plugins
    arch_tests -> surface_blazor
    arch_tests -> host
    arch_tests -> cli
    arch_tests -> testing
    arch_tests -> lang_spec
    arch_tests -> fs_io
end allow

guards
    with
        scope = arch_tests
    end with

    | id                     | kind   | target                                                                     |
    | no_multiline_string    | syntax | MultiLineRawStringLiteralToken                                             |
    | no_inline_compile_text | api    | ArchSpec.Architecture.IArchitectureSpecCompiler.CompileText                |
    | no_console_or_sleep    | api    | System.Console.WriteLine, System.Console.Write, System.Threading.Thread.Sleep |
end guards
