using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Exceptions;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Persistence;
using Lab.Api.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Features.Items.GetItem;

// Slice « lire un élément » : une requête en lecture seule, projetée directement vers la réponse.

/// <summary>Identifiant lu dans la route de <c>GET /items/{id}</c>.</summary>
public sealed record GetItemQuery(Guid Id) : IRequest<GetItemResponse>;

/// <summary>L'élément demandé.</summary>
public sealed record GetItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);

/// <summary>
/// Lit l'élément sans suivi des modifications et le projette en SQL vers la réponse.
/// Introuvable : <see cref="NotFoundException"/> (404).
/// </summary>
public sealed class GetItemHandler(AppDbContext db) : IRequestHandler<GetItemQuery, GetItemResponse>
{
    public async Task<GetItemResponse> HandleAsync(GetItemQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await db.Items
                .AsNoTracking()
                .Where(item => item.Id == request.Id)
                .Select(item => new GetItemResponse(item.Id, item.Title, item.CreatedAt))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);
    }
}

/// <summary><c>GET /items/{id}</c> : 200 avec l'élément, ou 404 ProblemDetails.</summary>
public sealed class GetItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/items/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.SendAsync(new GetItemQuery(id), cancellationToken)))
            .WithName("GetItem")
            .WithTags("Items")
            .ProducesProblem(StatusCodes.Status404NotFound);
}
