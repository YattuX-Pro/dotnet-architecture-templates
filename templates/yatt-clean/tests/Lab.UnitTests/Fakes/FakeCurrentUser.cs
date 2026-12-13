using Lab.Application.Authentication.Interfaces;

namespace Lab.UnitTests.Fakes;

/// <summary>Faux utilisateur courant : null pour un appel anonyme, sinon l'identifiant donné.</summary>
internal sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
{
    public Guid? UserId => userId;

    public bool IsAuthenticated => userId is not null;
}
