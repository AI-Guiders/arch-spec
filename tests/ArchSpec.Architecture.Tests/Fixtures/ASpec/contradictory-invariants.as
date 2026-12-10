module architecture contradictory
namespace Test.Arch

layers
    | id | kind     | pattern     |
    | a  | assembly | Test.A.*    |
    | b  | assembly | Test.B.*    |
end layers

allow
    a -> b
end allow

deny
    a -> b
    a -> ghost
end deny

invariants
    no_cycles = [a, missing_layer]
end invariants

end architecture
