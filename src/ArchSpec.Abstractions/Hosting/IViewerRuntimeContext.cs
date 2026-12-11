namespace ArchSpec.Abstractions.Hosting;

/// <summary>Startup runtime paths fixed at host boot.</summary>
public interface IViewerRuntimeContext
{
    string DefaultSpecDirectory => string.Empty;
}
