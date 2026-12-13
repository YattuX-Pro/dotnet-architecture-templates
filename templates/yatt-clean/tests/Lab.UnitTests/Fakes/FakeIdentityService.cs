using Lab.Application.Authentication.Interfaces;
using Lab.Application.Authentication.Models;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Faux service d'identité : des comptes en mémoire, mots de passe en clair (c'est un test).
/// <see cref="NextRegistration"/> permet de forcer la réponse de RegisterAsync (doublon, mot de passe faible…).
/// </summary>
internal sealed class FakeIdentityService : IIdentityService
{
    private readonly Dictionary<string, (AuthenticatedUser User, string Password)> _accounts = new(StringComparer.OrdinalIgnoreCase);

    public RegistrationResult? NextRegistration { get; set; }

    public AuthenticatedUser Add(string email, string password, params string[] roles)
    {
        var user = new AuthenticatedUser(Guid.CreateVersion7(), email, roles);
        _accounts[email] = (user, password);
        return user;
    }

    public Task<RegistrationResult> RegisterAsync(string email, string password, CancellationToken cancellationToken)
    {
        if (NextRegistration is { } forced)
        {
            return Task.FromResult(forced);
        }

        if (_accounts.ContainsKey(email))
        {
            return Task.FromResult(RegistrationResult.DuplicateEmail());
        }

        return Task.FromResult(RegistrationResult.Success(Add(email, password)));
    }

    public Task<AuthenticatedUser?> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.TryGetValue(email, out var account) && account.Password == password ? account.User : null);

    public Task<AuthenticatedUser?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.Values.Select(account => account.User).FirstOrDefault(user => user.Id == userId));
}
