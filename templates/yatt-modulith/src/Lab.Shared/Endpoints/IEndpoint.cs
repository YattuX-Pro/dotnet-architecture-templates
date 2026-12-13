using Microsoft.AspNetCore.Routing;

namespace Lab.Shared.Endpoints;

/// <summary>
/// La route HTTP d'une slice. Chaque slice déclare une classe <c>&lt;Cas&gt;Endpoint</c> qui implémente
/// cette interface ; elle est enregistrée par AddModuleComponents() et branchée par <see cref="EndpointExtensions.MapEndpoints"/>.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
