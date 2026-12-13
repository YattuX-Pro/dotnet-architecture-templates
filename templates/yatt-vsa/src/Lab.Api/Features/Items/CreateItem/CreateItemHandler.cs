using Lab.Api.Common.Exceptions;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Persistence;
using Lab.Api.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Lab.Api.Features.Items.CreateItem;

/// <summary>
/// Crée l'élément avec <see cref="AppDbContext"/>, sans dépôt intermédiaire.
/// Deux éléments ne peuvent pas porter le même titre : sinon <see cref="ConflictException"/> (409),
/// y compris quand deux requêtes arrivent en même temps (l'index unique de la base a le dernier mot).
/// </summary>
public sealed class CreateItemHandler(AppDbContext db, TimeProvider clock) : IRequestHandler<CreateItemCommand, CreateItemResponse>
{
    public async Task<CreateItemResponse> HandleAsync(CreateItemCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = Item.Create(request.Title, clock.GetUtcNow());
        // Vérification rapide, pour le cas courant : un message clair sans aller jusqu'à l'écriture.
        if (await db.Items.AnyAsync(existing => existing.Title == item.Title, cancellationToken))
        {
            throw DuplicateTitle(item.Title);
        }

        db.Items.Add(item);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Une requête simultanée a créé le même titre entre la vérification et l'écriture : l'index unique a tranché.
            throw DuplicateTitle(item.Title);
        }

        return new CreateItemResponse(item.Id, item.Title, item.CreatedAt);
    }

    private static ConflictException DuplicateTitle(string title) =>
        new($"Un élément porte déjà le titre « {title} ».");
}
