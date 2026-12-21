/// Плагины и точки расширения ArchSpec.
module architecture archspec.plugins
namespace ArchSpec.Self.Plugins

layers
    with
        kind = assembly
        group = "Plugins"
        role = plugin
        language = csharp
    end with

    | id                 | pattern                                                                               |
    | engine_plugins     | ArchSpec.Plugin.Engine.*                                                              |
    | viz_plugins        | ArchSpec.Plugin.Visualization.*, ArchSpec.Plugin.Widgets.*, ArchSpec.Stack.*        |
    | navigation_plugins | ArchSpec.Plugin.Navigation.*                                                          |
    | portal_plugins     | ArchSpec.Plugin.Portal.*                                                              |
end layers

allow
    engine_plugins -> abstractions
    engine_plugins -> modeling

    viz_plugins -> abstractions
    viz_plugins -> ui_core
    viz_plugins -> ui_extern

    navigation_plugins -> abstractions
    navigation_plugins -> fs_io

    portal_plugins -> abstractions
    portal_plugins -> modeling
    portal_plugins -> ui_core
    portal_plugins -> render_pipeline
    portal_plugins -> ui_extern

    execution -> engine_plugins
    surface_blazor -> viz_plugins
    host -> viz_plugins
    host -> navigation_plugins
    host -> portal_plugins
    cli -> viz_plugins
end allow

deny
    modeling -> engine_plugins
    modeling -> viz_plugins
    modeling -> navigation_plugins
    modeling -> portal_plugins

    engine_plugins -> viz_plugins
    engine_plugins -> navigation_plugins
    engine_plugins -> portal_plugins
    viz_plugins -> engine_plugins
    viz_plugins -> navigation_plugins
    viz_plugins -> portal_plugins
    navigation_plugins -> engine_plugins
    navigation_plugins -> viz_plugins
    navigation_plugins -> portal_plugins
    portal_plugins -> engine_plugins
    portal_plugins -> viz_plugins
    portal_plugins -> navigation_plugins

    engine_plugins -> surface_blazor
    engine_plugins -> host
    engine_plugins -> cli
    viz_plugins -> surface_blazor
    viz_plugins -> host
    viz_plugins -> cli
    navigation_plugins -> surface_blazor
    navigation_plugins -> host
    navigation_plugins -> cli
    portal_plugins -> surface_blazor
    portal_plugins -> host
    portal_plugins -> cli

    host -> engine_plugins
end deny
