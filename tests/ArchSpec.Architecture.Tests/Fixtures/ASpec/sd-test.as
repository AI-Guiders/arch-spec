module system sd_demo
namespace ArchSpec.Tests.Sd

boundary app_core as "Application Core"
    layers
        | id     | pattern     |
        | domain | Demo.Domain |
    end layers
end boundary

externals
    | id | kind | pattern        |
    | fs | api  | System.IO.File |
end externals

deny
    domain -> fs
end deny
