namespace Lab.Api.Common.Security;

/// <summary>
/// L'utilisateur de la requête en cours, sans rien savoir du jeton ni du serveur d'authentification.
/// Un handler qui a besoin de savoir qui appelle injecte cette interface, jamais <c>HttpContext.User</c>
/// (vérifié par les tests d'architecture).
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Identifiant stable de l'utilisateur, ou <see langword="null"/> si la requête est anonyme.</summary>
    string? Id { get; }

    bool HasPermission(string permission);
}
