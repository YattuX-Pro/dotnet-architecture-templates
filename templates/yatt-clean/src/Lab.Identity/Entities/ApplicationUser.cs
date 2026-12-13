using Microsoft.AspNetCore.Identity;

namespace Lab.Identity.Entities;

/// <summary>
/// Un compte utilisateur. Hérite d'IdentityUser (adresse, empreinte du mot de passe, compteur d'échecs, verrouillage…).
/// Ajoutez ici les champs propres à vos comptes (nom affiché, date de création…), puis une migration.
/// Ce type ne sort jamais de Lab.Identity : l'Application ne voit qu'AuthenticatedUser.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        // Identifiant généré par le code, ordonné dans le temps (comme Item) : les index restent compacts.
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }
}
