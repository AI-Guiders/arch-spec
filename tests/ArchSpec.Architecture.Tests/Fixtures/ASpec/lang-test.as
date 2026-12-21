module architecture lang_test
namespace ArchSpec.Tests

layers
    with
        kind = assembly
    end with

    | id     | language   | pattern      |
    | model  | fsharp     | Sample.Model |
    | web    | typescript | Sample.Web   |
    | shared | any        | Sample.Any   |
end layers
