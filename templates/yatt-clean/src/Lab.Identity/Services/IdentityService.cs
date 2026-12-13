using Lab.Application.Authentication.Interfaces;
using Lab.Application.Authentication.Models;
using Lab.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lab.Identity.Services;

/// <summary>
/// Implémente <see cref="IIdentityService"/> avec le UserManager d'ASP.NET Core Identity, qui gère pour nous
/// le hachage des mots de passe (PBKDF2), l'unicité des adresses et le verrouillage après plusieurs échecs.
/// Les types d'Identity (ApplicationUser, IdentityResult) restent ici : on renvoie des modèles de l'Application.
/// </summary>
internal sealed class IdentityService(UserManager<ApplicationUser> userManager) : IIdentityService
{
    public async Task<RegistrationResult> RegisterAsync(string email, string password, CancellationToken cancellationToken)
    {
        // Identity exige un nom d'utilisateur : on prend l'adresse, ce qui évite un second identifiant à retenir.
        var user = new ApplicationUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, password);

        if (result.Succeeded)
        {
            return RegistrationResult.Success(new AuthenticatedUser(user.Id, email, []));
        }

        if (result.Errors.Any(error => error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return RegistrationResult.DuplicateEmail();
        }

        var passwordErrors = result.Errors
            .Where(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
            .Select(error => error.Description)
            .ToList();
        if (passwordErrors.Count > 0)
        {
            return RegistrationResult.InvalidPassword(passwordErrors);
        }

        throw new InvalidOperationException(
            "Création du compte refusée : " + string.Join(" ; ", result.Errors.Select(error => $"{error.Code} {error.Description}")));
    }

    public async Task<AuthenticatedUser?> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Compte l'échec ; au-delà de Lockout.MaxFailedAccessAttempts, le compte est verrouillé un moment.
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return await ToAuthenticatedUserAsync(user);
    }

    public async Task<AuthenticatedUser?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.Users.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        return user is null ? null : await ToAuthenticatedUserAsync(user);
    }

    private async Task<AuthenticatedUser> ToAuthenticatedUserAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new AuthenticatedUser(user.Id, user.Email!, [.. roles]);
    }
}
