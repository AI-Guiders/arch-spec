/// Целевая архитектура ASpec + MSpec (default = deny).
module system aspec_mspec.topology
    namespace Guiders.Architecture.Self

    import architectures from Guiders.Architecture.Self.Layers.Modeling
    import architectures from Guiders.Architecture.Self.Layers.Architecture
    import architectures from Guiders.Architecture.Self.Boundaries
    import texts from Guiders.Architecture.Self.Texts

    allow
        modeling_language -> modeling_core
        modeling_parse -> modeling_core
        modeling_parse -> modeling_language
        modeling_relations -> modeling_core
        modeling_session -> modeling_core
        modeling_session -> modeling_relations

        ide_session -> modeling_core
        ide_session -> modeling_language
        ide_session -> modeling_relations
        ide_session -> modeling_session
        ide_session -> relations_exec
        ide_session -> fs_io

        relations_exec -> modeling_core
        relations_exec -> modeling_relations
        relations_exec -> modeling_session
        relations_exec -> fs_io

        arch_core -> modeling_core
        arch_core -> modeling_parse
        arch_core -> modeling_relations

        arch_render -> arch_core
        arch_render -> modeling_core

        arch_engine_archunit -> arch_core
        arch_engine_archunit -> modeling_core

        arch_engine_roslyn -> arch_core
        arch_engine_roslyn -> modeling_core
        arch_engine_roslyn -> modeling_relations
        arch_engine_roslyn -> relations_exec

        arch_cli -> arch_core
        arch_cli -> arch_render
        arch_cli -> arch_engine_archunit
        arch_cli -> arch_engine_roslyn
        arch_cli -> modeling_core
        arch_cli -> modeling_parse
        arch_cli -> modeling_relations
        arch_cli -> modeling_session
        arch_cli -> ide_session
        arch_cli -> fs_io
    end allow

    deny
        modeling_core -> ui_extern
        modeling_core -> fs_io
        modeling_language -> ui_extern
        modeling_language -> fs_io
        modeling_parse -> ui_extern
        modeling_parse -> fs_io
        modeling_relations -> ui_extern
        modeling_relations -> fs_io
        modeling_session -> ui_extern
        modeling_session -> fs_io

        arch_core -> ui_extern
        arch_core -> fs_io
        arch_render -> ui_extern
        arch_render -> fs_io
        arch_engine_archunit -> ui_extern
        arch_engine_archunit -> fs_io
        arch_engine_roslyn -> ui_extern
        arch_engine_roslyn -> fs_io
        arch_engine_roslyn -> ide_session
        arch_engine_roslyn -> modeling_session
        arch_cli -> ui_extern
    end deny

    invariants
        default = deny
        no_cycles = [ modeling_core, modeling_language, modeling_parse, modeling_relations, modeling_session, ide_session, relations_exec, arch_core, arch_render, arch_engine_archunit, arch_engine_roslyn, arch_cli ]
    end invariants
end system
