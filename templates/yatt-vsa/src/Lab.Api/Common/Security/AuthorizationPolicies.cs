namespace Lab.Api.Common.Security;

/// <summary>
/// Noms des politiques d'autorisation. Une politique par permission, exprimée en « scope » OAuth
/// (<c>ressource:action</c>) : le jeton porte la liste de ce que son détenteur a le droit de faire.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Créer ou modifier des éléments. Exige le scope <c>items:write</c>.</summary>
    public const string ItemsWrite = "items:write";
}
