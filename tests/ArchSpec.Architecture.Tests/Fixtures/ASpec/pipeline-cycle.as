module architecture pipeline_cycle
namespace ArchSpec.Tests.PipelineCycle

pipeline Cyclic
    stage a { }
    stage b { }
    a -> b
    b -> a
end pipeline
