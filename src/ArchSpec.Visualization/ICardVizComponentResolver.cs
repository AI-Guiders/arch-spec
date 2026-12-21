namespace ArchSpec.Visualization;

public interface ICardVizComponentResolver
{
    Type? TryGetComponentType(string renderPluginId);
}
