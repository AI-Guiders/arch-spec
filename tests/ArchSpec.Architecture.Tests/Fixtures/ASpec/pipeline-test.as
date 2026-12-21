module architecture pipeline_demo
namespace ArchSpec.Tests.Pipeline

layers
    | id     | pattern     |
    | parse  | Demo.Parse  |
    | render | Demo.Render |
end layers

pipeline MainPipeline as "Main"
    stage parse_stage { layer = parse }
    pipeline NestedCheck
        stage step1 { }
        stage step2 { }
        step1 -> step2
    end pipeline
    stage render_stage { layer = render }

    parse_stage -> NestedCheck
    NestedCheck -> render_stage
end pipeline
