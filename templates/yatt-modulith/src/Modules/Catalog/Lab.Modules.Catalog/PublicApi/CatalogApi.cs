using Lab.Modules.Catalog.Contracts;
using Lab.Modules.Catalog.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.PublicApi;

/// <summary>Implémentation de <see cref="ICatalogApi"/> : ne renvoie que des DTO du contrat, jamais une entité.</summary>
internal sealed class CatalogApi(CatalogDbContext db) : ICatalogApi
{
    public Task<CatalogItem?> GetItemAsync(Guid id, CancellationToken cancellationToken) =>
        db.Items
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new CatalogItem(item.Id, item.Title))
            .SingleOrDefaultAsync(cancellationToken);
}
