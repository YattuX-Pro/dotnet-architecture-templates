using Lab.Application.Features.Auth.Commands.Login;
using Lab.Domain.Exceptions;
using Lab.UnitTests.Fakes;

namespace Lab.UnitTests.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandHandlerTests
{
    private static readonly DateTimeOffset ExpiresAt = new(2026, 12, 14, 9, 15, 0, TimeSpan.Zero);
    private readonly FakeIdentityService _identity = new();
    private readonly FakeTokenService _tokens = new(ExpiresAt);

    [Fact]
    public async Task HandleAsync_renvoie_un_jeton_Bearer_pour_des_identifiants_corrects()
    {
        var user = _identity.Add("ada@lab.dev", "Motdepasse1");
        var handler = new LoginCommandHandler(_identity, _tokens);

        var response = await handler.HandleAsync(new LoginCommand("ada@lab.dev", "Motdepasse1"), TestContext.Current.CancellationToken);

        response.ShouldBe(new LoginResponse("token-de-ada@lab.dev", "Bearer", ExpiresAt));
        _tokens.IssuedFor.ShouldHaveSingleItem().ShouldBe(user);
    }

    [Theory]
    [InlineData("ada@lab.dev", "MauvaisMotdepasse1")]
    [InlineData("inconnu@lab.dev", "Motdepasse1")]
    public async Task HandleAsync_leve_UnauthorizedException_avec_le_meme_message_dans_tous_les_cas(string email, string password)
    {
        _identity.Add("ada@lab.dev", "Motdepasse1");
        var handler = new LoginCommandHandler(_identity, _tokens);

        var exception = await Should.ThrowAsync<UnauthorizedException>(
            () => handler.HandleAsync(new LoginCommand(email, password), TestContext.Current.CancellationToken));

        exception.Message.ShouldBe(LoginCommandHandler.InvalidCredentialsMessage);
        _tokens.IssuedFor.ShouldBeEmpty();
    }

    [Fact]
    public void ToString_ne_revele_jamais_le_mot_de_passe() =>
        new LoginCommand("ada@lab.dev", "Secret123").ToString().ShouldNotContain("Secret123");
}
