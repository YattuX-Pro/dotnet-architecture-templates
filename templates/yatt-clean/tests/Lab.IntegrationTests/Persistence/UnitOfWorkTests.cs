using Lab.Domain.Abstractions;
using Lab.Domain.Items.Entities;
using Lab.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Persistence;

// Vérifie le Unit of Work EF Core contre un vrai PostgreSQL : chaque test ouvre un scope
// (comme une requête HTTP) pour écrire, puis un autre pour relire ce qui est vraiment en base.
public sealed class UnitOfWorkTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public void Les_depots_d_une_meme_requete_sont_les_memes_instances()
    {
        using var scope = factory.Services.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        unitOfWork.Items.ShouldBeSameAs(unitOfWork.Items);
        scope.ServiceProvider.GetRequiredService<IUnitOfWork>().ShouldBeSameAs(unitOfWork);
    }

    [Fact]
    public async Task Rien_n_est_ecrit_tant_que_SaveChangesAsync_n_est_pas_appele()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = Item.Create("Jamais enregistré", DateTimeOffset.UtcNow);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Items.Add(item);
        }

        (await FindAsync(item.Id, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_enregistre_tout_ce_que_les_depots_ont_prepare()
    {
        var ct = TestContext.Current.CancellationToken;
        var first = Item.Create("Premier", DateTimeOffset.UtcNow);
        var second = Item.Create("Second", DateTimeOffset.UtcNow);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            unitOfWork.Items.Add(first);
            unitOfWork.Items.Add(second);

            var written = await unitOfWork.SaveChangesAsync(ct);
            written.ShouldBe(2);
        }

        (await FindAsync(first.Id, ct)).ShouldNotBeNull();
        (await FindAsync(second.Id, ct)).ShouldNotBeNull();
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_annule_tout_si_une_erreur_survient()
    {
        var ct = TestContext.Current.CancellationToken;
        var saved = Item.Create("Enregistré puis annulé", DateTimeOffset.UtcNow);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await Should.ThrowAsync<InvalidOperationException>(() => unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    unitOfWork.Items.Add(saved);
                    await unitOfWork.SaveChangesAsync(token); // écrit dans la transaction, pas encore validé
                    throw new InvalidOperationException("Échec au milieu du cas d'utilisation.");
                },
                ct));
        }

        (await FindAsync(saved.Id, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_valide_tout_si_l_operation_reussit()
    {
        var ct = TestContext.Current.CancellationToken;
        var item = Item.Create("Validé", DateTimeOffset.UtcNow);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await unitOfWork.ExecuteInTransactionAsync(
                token =>
                {
                    unitOfWork.Items.Add(item);
                    return Task.CompletedTask;
                },
                ct);
        }

        (await FindAsync(item.Id, ct)).ShouldNotBeNull();
    }

    private async Task<Item?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Items.GetByIdAsync(id, cancellationToken);
    }
}
