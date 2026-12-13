using Lab.Identity.Persistence.Contexts;
using Lab.Infrastructure.Persistence.Contexts;
using Lab.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Persistence;

// Deux DbContext, deux jeux de migrations, une seule base : on vérifie que chacun est à jour.
public sealed class MigrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Toutes_les_migrations_sont_appliquees_au_demarrage()
    {
        var ct = TestContext.Current.CancellationToken;
        _ = factory.Server; // démarre l'API, donc applique les migrations (environnement Development)
        await using var scope = factory.Services.CreateAsyncScope();

        (await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetPendingMigrationsAsync(ct)).ShouldBeEmpty();
        (await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Database.GetPendingMigrationsAsync(ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Le_modele_ne_contient_aucun_changement_sans_migration()
    {
        await using var scope = factory.Services.CreateAsyncScope();

        // Échoue si une entité ou une configuration a changé sans « dotnet ef migrations add » (voir docs/persistence.md).
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.HasPendingModelChanges()
            .ShouldBeFalse("AppDbContext a changé : ajoutez une migration.");
        scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Database.HasPendingModelChanges()
            .ShouldBeFalse("AppIdentityDbContext a changé : ajoutez une migration.");
    }

    [Fact]
    public async Task Les_tables_des_comptes_sont_dans_le_schema_identity()
    {
        var ct = TestContext.Current.CancellationToken;
        _ = factory.Server;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var tables = await db.Database
            .SqlQuery<string>($"SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'identity'")
            .ToListAsync(ct);

        tables.ShouldContain("AspNetUsers");
        tables.ShouldContain("__EFMigrationsHistory");
    }
}
