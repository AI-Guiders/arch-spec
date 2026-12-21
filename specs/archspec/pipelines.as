/// Конвейеры обработки и визуализации ArchSpec.
module architecture archspec.pipelines
namespace ArchSpec.Self.Pipelines

layers
    with
        kind = assembly
        group = "Pipelines"
        role = execution
        language = csharp
    end with

    | id              | pattern                      |
    | render_pipeline | ArchSpec.Architecture.Render |
end layers

allow
    render_pipeline -> modeling

    execution -> render_pipeline
    portal_plugins -> render_pipeline
    cli -> render_pipeline
end allow

deny
    modeling -> render_pipeline
    render_pipeline -> surface_blazor
    render_pipeline -> ui_extern
    host -> render_pipeline
end deny

pipeline ArchitectureVerification as "Конвейер проверки архитектуры"
    stage compile_spec { layer = modeling }
    pipeline ObserveAndCheck
        stage observe_code { layer = engine_plugins }
        stage evaluate_policy { layer = modeling }
        observe_code -> evaluate_policy
    end pipeline
    stage render_scene { layer = render_pipeline }

    compile_spec -> ObserveAndCheck
    ObserveAndCheck -> render_scene
end pipeline
