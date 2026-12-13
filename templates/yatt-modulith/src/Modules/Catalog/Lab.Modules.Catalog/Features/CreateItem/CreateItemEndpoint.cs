using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lab.Modules.Catalog.Features.CreateItem;

/// <summary>
/// <c>POST /catalog/items</c> : 201 avec l'élément créé et son adresse.
/// Réservé aux jetons qui portent le scope <c>catalog:write</c> : 401 sans jeton, 403 sans le scope.
/// </summary>
internal sealed class CreateItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/catalog/items", async (CreateItemCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var item = await sender.SendAsync(command, cancellationToken);
                return TypedResults.Created($"/catalog/items/{item.Id}", item);
            })
            .WithName("CreateItem")
            .WithTags("Catalog")
            .RequireAuthorization(CatalogPermissions.Write)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
}
