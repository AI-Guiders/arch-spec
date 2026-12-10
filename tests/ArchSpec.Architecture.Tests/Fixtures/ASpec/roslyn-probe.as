module architecture roslyn_probe
namespace Test.Arch

layers
    | id        | kind     | pattern              |
    | modeling  | assembly | Probe.Modeling.*     |
    | execution | assembly | Probe.Execution.*    |
    | fs_io     | api      | System.IO.File       |
end layers

deny
    modeling -> execution
    modeling -> fs_io
end deny

end architecture
