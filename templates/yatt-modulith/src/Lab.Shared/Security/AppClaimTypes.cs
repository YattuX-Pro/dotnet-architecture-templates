namespace Lab.Shared.Security;

/// <summary>
/// Les claims normalisées de l'application. <c>ClaimsMappingTransformation</c> (dans l'hôte, <c>Lab.Api/Security</c>) les calcule à partir du jeton,
/// quel que soit le serveur d'authentification ; le reste du code ne lit qu'elles, jamais les claims du fournisseur.
/// Le préfixe évite toute confusion avec une claim du même nom venue du jeton.
/// </summary>
public static class AppClaimTypes
{
    /// <summary>Identifiant stable de l'utilisateur.</summary>
    public const string UserId = "app:user_id";

    /// <summary>Une permission accordée (<c>ressource:action</c>), une claim par permission.</summary>
    public const string Permission = "app:permission";

    /// <summary>Type de l'identité qui porte les claims normalisées.</summary>
    public const string MappedIdentityType = "app:claims-mapping";
}
