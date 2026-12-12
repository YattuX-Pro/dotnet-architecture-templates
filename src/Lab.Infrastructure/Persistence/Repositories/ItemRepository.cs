using Lab.Domain.Items.Entities;
using Lab.Domain.Items.Repositories;
using Lab.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Lab.Infrastructure.Persistence.Repositories;

/// <summary>
/// Adaptateur EF Core. Add ne fait que marquer l'entité « à insérer » dans le DbContext :
/// l'écriture en base a lieu quand le cas d'utilisation appelle IUnitOfWork.SaveChangesAsync.
/// </summary>
internal sealed class ItemRepository(AppDbContext db) : IItemRepository
{
    public Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Items.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<bool> ExistsWithTitleAsync(string title, CancellationToken cancellationToken) =>
        db.Items.AnyAsync(item => item.Title == title, cancellationToken);

    public void Add(Item item) => db.Items.Add(item);
}
