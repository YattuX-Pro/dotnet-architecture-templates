using Lab.IntegrationTests.Fixtures;
using Lab.Modules.Catalog.Persistence;
using Lab.Modules.Orders.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Persistence;

// Chaque module a ses propres migrations : on vérifie chaque DbContext séparément.
public sealed class MigrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    public static TheoryData<Type> ModuleContexts => [typeof(CatalogDbContext), typeof(OrdersDbContext)];

    [Theory]
    [MemberData(nameof(ModuleContexts))]
    public async Task Toutes_les_migrations_du_module_sont_appliquees_au_demarrage(Type contextType)
    {
        _ = factory.Server; // démarre l'API, donc applique les migrations (environnement Development)
        await using var scope = factory.Services.CreateAsyncScope();
        var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);

        var pending = await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);

        pending.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(ModuleContexts))]
    public async Task Le_modele_du_module_ne_contient_aucun_changement_sans_migration(Type contextType)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);

        // Échoue si une entité ou une configuration du module a changé sans « dotnet ef migrations add ».
        db.Database.HasPendingModelChanges().ShouldBeFalse($"Le modèle de {contextType.Name} a changé : ajoutez une migration (voir docs/persistence.md).");
    }
}
