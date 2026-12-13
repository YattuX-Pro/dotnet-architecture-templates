using Lab.Application.Features.Auth.Queries.GetCurrentUser;
using Lab.Domain.Exceptions;
using Lab.UnitTests.Fakes;

namespace Lab.UnitTests.Application.Features.Auth.Queries.GetCurrentUser;

public sealed class GetCurrentUserQueryHandlerTests
{
    private readonly FakeIdentityService _identity = new();

    [Fact]
    public async Task HandleAsync_renvoie_le_profil_de_l_utilisateur_du_jeton()
    {
        var user = _identity.Add("ada@lab.dev", "Motdepasse1", "admin");
        var handler = new GetCurrentUserQueryHandler(new FakeCurrentUser(user.Id), _identity);

        var response = await handler.HandleAsync(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        response.Id.ShouldBe(user.Id);
        response.Email.ShouldBe("ada@lab.dev");
        response.Roles.ShouldBe(["admin"]);
    }

    [Fact]
    public async Task HandleAsync_leve_UnauthorizedException_pour_un_appel_anonyme()
    {
        var handler = new GetCurrentUserQueryHandler(new FakeCurrentUser(null), _identity);

        await Should.ThrowAsync<UnauthorizedException>(
            () => handler.HandleAsync(new GetCurrentUserQuery(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task HandleAsync_leve_NotFoundException_si_le_compte_n_existe_plus()
    {
        var handler = new GetCurrentUserQueryHandler(new FakeCurrentUser(Guid.NewGuid()), _identity);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.HandleAsync(new GetCurrentUserQuery(), TestContext.Current.CancellationToken));
    }
}
