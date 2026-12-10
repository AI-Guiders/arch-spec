module architecture greenfield_app
namespace Greenfield.App

layers
    with
        kind = assembly
    end with

    | id        | pattern                  |
    | core      | Greenfield.App.Core      |
    | execution | Greenfield.App.Execution |
end layers

allow
    execution -> core
end allow

deny
    core -> execution
end deny

invariants
    default = deny
    no_cycles = [core, execution]
end invariants

end architecture
