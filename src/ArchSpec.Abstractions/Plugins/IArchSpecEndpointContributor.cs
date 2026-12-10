using Microsoft.AspNetCore.Routing;

namespace ArchSpec.Abstractions.Plugins;

/// <summary>Optional HTTP surface for authoring / ops tooling (diagnostics, capabilities, …).</summary>
public interface IArchSpecEndpointContributor
{
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
