using Lab.Modules.Catalog.Domain;
using Lab.Modules.Catalog.Persistence;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.Features.GetItem;

// Slice « lire un élément » : une requête en lecture seule, projetée directement vers la réponse.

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
