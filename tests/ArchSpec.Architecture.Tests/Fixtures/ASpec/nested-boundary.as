module system nested_demo
namespace ArchSpec.Tests.Nested

boundary outer as "Outer"
    boundary inner as "Inner"
        layers
            | id   | pattern    |
            | core | Demo.Core  |
        end layers
    end boundary
end boundary
