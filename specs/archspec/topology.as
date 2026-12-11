/// Целевая архитектура самого ArchSpec (default = deny).
module system archspec.topology
namespace ArchSpec.Self

import architectures from ArchSpec.Self.Boundaries
import texts from ArchSpec.Self.Texts

layers
    with
        kind = assembly
        group = "Core & Modeling"
    end with

    | id           | role     | pattern                                                                |
    | abstractions | contract | ArchSpec.Abstractions                                                  |
    | modeling     | modeling | ArchSpec.Modeling                                                      |
    | arch_domain  | plugin   | ArchSpec.Architecture, ArchSpec.Architecture.*, ArchSpec.Plugin.Engine.* |

    with
        kind = assembly
        group = "UI & Surface"
    end with

    | id             | role      | pattern                                                               |
    | ui_core        | execution | ArchSpec.Viz, ArchSpec.Composition                                    |
    | viz_plugins    | plugin    | ArchSpec.Plugin.Viz.*, ArchSpec.Plugin.Widgets.*, ArchSpec.Stack.SelfMade |
    | surface_blazor | surface   | ArchSpec.Surface.Blazor                                               |
    | apps           | surface   | ArchSpec.Host, asc                                                    |
end layers

colors
    by = role
    palette = arch_default
end colors

allow
    modeling -> abstractions

    arch_domain -> modeling
    arch_domain -> abstractions

    ui_core -> abstractions
    ui_core -> modeling

    viz_plugins -> abstractions
    viz_plugins -> arch_domain
    viz_plugins -> ui_core

    surface_blazor -> abstractions
    surface_blazor -> modeling
    surface_blazor -> ui_core
    surface_blazor -> viz_plugins

    apps -> abstractions
    apps -> modeling
    apps -> arch_domain
    apps -> ui_core
    apps -> viz_plugins
    apps -> surface_blazor
end allow

deny
    modeling -> arch_domain
    modeling -> ui_core
    modeling -> surface_blazor
    modeling -> ui_extern
    modeling -> fs_io

    arch_domain -> surface_blazor
    arch_domain -> ui_extern
end deny

invariants
    default = deny
    no_cycles = [abstractions, modeling, arch_domain, ui_core, viz_plugins, surface_blazor, apps]
end invariants
