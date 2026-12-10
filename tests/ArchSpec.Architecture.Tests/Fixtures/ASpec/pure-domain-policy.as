module architecture pure_domain
namespace Pure.Domain

layers
    | id   | kind     | pattern   |
    | core | assembly | Pure.Core |
    | app  | assembly | Pure.App  |
end layers

allow
    app -> core
end allow

invariants
    default = deny
    no_cycles = [core, app]
end invariants

end architecture
