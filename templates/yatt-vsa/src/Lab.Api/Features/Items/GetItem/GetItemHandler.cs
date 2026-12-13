using Lab.Api.Common.Exceptions;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Persistence;
using Lab.Api.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Features.Items.GetItem;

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
