using Lab.Application.Authentication.Interfaces;
using Lab.Application.Authentication.Models;

namespace Lab.UnitTests.Fakes;

/// <summary>Faux émetteur de jetons : un texte lisible au lieu d'un vrai JWT, et note pour qui il a été émis.</summary>
internal sealed class FakeTokenService(DateTimeOffset expiresAt) : ITokenService
{
    public List<AuthenticatedUser> IssuedFor { get; } = [];

    public AccessToken CreateAccessToken(AuthenticatedUser user)
    {
        IssuedFor.Add(user);
        return new AccessToken($"token-de-{user.Email}", expiresAt);
    }
}
