module architecture test_violation
namespace Test.Arch

layers
    | id        | kind     | pattern                        |
    | execution | assembly | AIGuiders.Platform.Execution.* |
    | modeling  | assembly | AIGuiders.Platform.Modeling.*  |
end layers

allow
    modeling -> execution
end allow

/// Execution depends on Modeling in reality, so denying it must fail
deny
    execution -> modeling
end deny

end architecture
