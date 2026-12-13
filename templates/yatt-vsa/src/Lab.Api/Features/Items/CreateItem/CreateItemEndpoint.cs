using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Security;

namespace Lab.Api.Features.Items.CreateItem;

/// <summary>
/// <c>POST /items</c> : 201 avec l'élément créé et son adresse.
/// Réservé aux jetons qui portent le scope <c>items:write</c> : 401 sans jeton, 403 sans le scope.
/// </summary>
public sealed class CreateItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/items", async (CreateItemCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var item = await sender.SendAsync(command, cancellationToken);
                return TypedResults.Created($"/items/{item.Id}", item);
            })
            .WithName("CreateItem")
            .WithTags("Items")
            .RequireAuthorization(AuthorizationPolicies.ItemsWrite)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
}
