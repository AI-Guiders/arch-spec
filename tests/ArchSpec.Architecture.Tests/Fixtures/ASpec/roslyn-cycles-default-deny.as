module architecture roslyn_cycles
namespace Test.Arch

layers
    | id    | kind     | pattern |
    | alpha | assembly | Alpha.* |
    | beta  | assembly | Beta.*  |
end layers

invariants
    default = deny
    no_cycles = [alpha, beta]
end invariants

end architecture
