using Lab.Api.Common.Persistence;
using Lab.Api.Domain.Items;
using Lab.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lab.IntegrationTests.Persistence;

// Le handler vérifie l'unicité du titre avant d'écrire, mais deux requêtes simultanées peuvent passer cette vérification.
// Ce test écrit directement en base, sans le handler, pour prouver que l'index unique refuse le doublon
// et que l'erreur est bien reconnue (le handler la traduit alors en 409).
public sealed class UniqueTitleTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task La_base_refuse_deux_elements_du_meme_titre()
    {
        var ct = TestContext.Current.CancellationToken;
        _ = factory.Server;
        var title = $"Doublon {Guid.NewGuid()}";
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Items.Add(Item.Create(title, DateTimeOffset.UtcNow));
        db.Items.Add(Item.Create(title, DateTimeOffset.UtcNow));

        var exception = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));

        exception.IsUniqueViolation().ShouldBeTrue();
    }
}
