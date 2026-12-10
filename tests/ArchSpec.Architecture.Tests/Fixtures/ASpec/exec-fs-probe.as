module architecture exec_fs_probe
namespace Test.Arch

layers
    | id        | kind     | pattern                             |
    | execution | assembly | AIGuiders.Platform.Execution.*      |
    | fs_io     | api      | System.IO.File, System.IO.Directory |
end layers

deny
    execution -> fs_io
end deny

end architecture
