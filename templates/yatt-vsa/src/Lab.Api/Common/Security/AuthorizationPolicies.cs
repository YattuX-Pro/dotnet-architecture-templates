namespace Lab.Api.Common.Security;

/// <summary>
/// Noms des politiques d'autorisation. Une politique par permission (<c>ressource:action</c>), enregistrée par
/// <see cref="PermissionPolicies.AddPermissionPolicies"/>. Le jeton accorde la permission par un scope, un rôle...
/// selon le serveur d'authentification : voir <see cref="ClaimsMappingOptions.Permissions"/>.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Créer ou modifier des éléments. Exige la permission <c>items:write</c>.</summary>
    public const string ItemsWrite = "items:write";
}
