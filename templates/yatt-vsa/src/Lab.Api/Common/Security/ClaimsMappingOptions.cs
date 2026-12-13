using System.ComponentModel.DataAnnotations;

namespace Lab.Api.Common.Security;

/// <summary>
/// Où trouver, dans le jeton, l'identifiant de l'utilisateur et ses permissions. Lu dans la section
/// <c>Authentication:Claims</c> et vérifié au démarrage. Changer de serveur d'authentification (Keycloak, Entra ID,
/// Auth0, Okta...) revient à changer ces valeurs : le code ne bouge pas.
/// </summary>
public sealed class ClaimsMappingOptions
{
    public const string SectionName = "Authentication:Claims";

    /// <summary>Claim qui porte l'identifiant stable de l'utilisateur : <c>sub</c> en OpenID Connect, <c>oid</c> chez Entra ID.</summary>
    [Required(AllowEmptyStrings = false)]
    public string UserId { get; init; } = "sub";

    /// <summary>
    /// Claims qui portent les permissions, lues dans l'ordre et cumulées : <c>scope</c>, <c>scp</c>, <c>permissions</c>, <c>roles</c>...
    /// Un chemin pointé lit une claim JSON imbriquée : <c>realm_access.roles</c> (rôles de realm Keycloak).
    /// </summary>
    [MinLength(1)]
    public IReadOnlyList<string> Permissions { get; init; } = [];
}
