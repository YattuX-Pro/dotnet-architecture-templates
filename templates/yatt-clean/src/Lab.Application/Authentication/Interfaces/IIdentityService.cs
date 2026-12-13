using Lab.Application.Authentication.Models;

namespace Lab.Application.Authentication.Interfaces;

/// <summary>
/// Port vers la gestion des comptes : créer un compte, vérifier un mot de passe, retrouver un utilisateur.
/// L'implémentation (ASP.NET Core Identity) vit dans le projet Lab.Identity ; l'Application n'en connaît rien,
/// on pourrait la remplacer par un fournisseur externe sans toucher aux cas d'utilisation.
/// </summary>
public interface IIdentityService
{
    /// <summary>Crée un compte. Le résultat dit pourquoi ça a échoué, sans lever d'exception.</summary>
    Task<RegistrationResult> RegisterAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Vérifie l'adresse et le mot de passe. Renvoie null si l'un des deux est faux ou si le compte est
    /// temporairement verrouillé après trop d'échecs : l'appelant ne doit pas pouvoir distinguer ces cas.
    /// </summary>
    Task<AuthenticatedUser?> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>Retrouve un utilisateur par son identifiant, ou null s'il n'existe plus.</summary>
    Task<AuthenticatedUser?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);
}
