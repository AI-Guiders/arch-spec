namespace ArchSpec.Architecture.Render;

public enum RenderFormat
{
    Elk,
    ArchitectureBeta,
}

public sealed record RenderResult(
    string Format,
    string Text);

public interface IArchitectureSceneRenderer
{
    RenderFormat Format { get; }
    RenderResult Render(ArchitectureScene scene);
}

public interface IArchitectureRenderPipeline
{
    RenderResult Render(ArchitectureScene scene, RenderFormat format = RenderFormat.Elk);
}
