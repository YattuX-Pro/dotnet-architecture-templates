using Lab.Modules.Catalog.Domain;
using Lab.Modules.Catalog.Persistence;
using Lab.Shared.Endpoints;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.Features.GetItem;

// Slice « lire un élément » : une requête en lecture seule, projetée directement vers la réponse.

/// <summary>Identifiant lu dans la route de <c>GET /catalog/items/{id}</c>.</summary>
internal sealed record GetItemQuery(Guid Id) : IRequest<GetItemResponse>;

/// <summary>L'élément demandé.</summary>
/// <param name="OrderedQuantity">Quantité totale commandée, tenue à jour par les événements du module Orders.</param>
internal sealed record GetItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt, int OrderedQuantity);

/// <summary>
/// Lit l'élément sans suivi des modifications et le projette en SQL vers la réponse.
/// Introuvable : <see cref="NotFoundException"/> (404).
/// </summary>
internal sealed class GetItemHandler(CatalogDbContext db) : IRequestHandler<GetItemQuery, GetItemResponse>
{
    public async Task<GetItemResponse> HandleAsync(GetItemQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await db.Items
                .AsNoTracking()
                .Where(item => item.Id == request.Id)
                .Select(item => new GetItemResponse(item.Id, item.Title, item.CreatedAt, item.OrderedQuantity))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);
    }
}

/// <summary><c>GET /catalog/items/{id}</c> : 200 avec l'élément, ou 404 ProblemDetails.</summary>
internal sealed class GetItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/catalog/items/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new GetItemQuery(id), cancellationToken)))
            .WithName("GetItem")
            .WithTags("Catalog")
            .ProducesProblem(StatusCodes.Status404NotFound);
}
