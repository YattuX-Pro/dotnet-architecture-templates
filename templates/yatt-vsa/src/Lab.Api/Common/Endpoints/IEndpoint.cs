namespace Lab.Api.Common.Endpoints;

/// <summary>
/// La route HTTP d'une slice. Chaque slice déclare une classe <c>&lt;Cas&gt;Endpoint</c> qui implémente
/// cette interface ; elle est trouvée et branchée automatiquement par <see cref="EndpointExtensions"/>.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
