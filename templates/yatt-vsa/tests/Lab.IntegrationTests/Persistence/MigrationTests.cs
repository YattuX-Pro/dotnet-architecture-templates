using Lab.Api.Common.Persistence;
using Lab.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Persistence;

public sealed class MigrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Toutes_les_migrations_sont_appliquees_au_demarrage()
    {
        _ = factory.Server; // démarre l'API, donc applique les migrations (environnement Development)
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);

        pending.ShouldBeEmpty();
    }

    [Fact]
    public async Task Le_modele_ne_contient_aucun_changement_sans_migration()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Échoue si une entité ou une configuration a changé sans « dotnet ef migrations add ».
        db.Database.HasPendingModelChanges().ShouldBeFalse("Le modèle a changé : ajoutez une migration (voir docs/persistence.md).");
    }
}
