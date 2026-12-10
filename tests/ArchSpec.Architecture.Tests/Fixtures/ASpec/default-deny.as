module architecture test_default_deny
namespace Test.Arch

layers
    | id        | kind     | pattern                        |
    | execution | assembly | AIGuiders.Platform.Execution.* |
    | modeling  | assembly | AIGuiders.Platform.Modeling.*  |
end layers

invariants
    default = deny
end invariants

end architecture
