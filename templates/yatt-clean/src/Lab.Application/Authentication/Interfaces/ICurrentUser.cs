namespace Lab.Application.Authentication.Interfaces;

/// <summary>
/// L'utilisateur qui appelle l'API, tel que l'a reconnu son jeton. L'Application ne sait pas d'où vient
/// l'information (en-tête HTTP, jeton JWT…) : l'Api fournit l'implémentation, à partir du HttpContext.
/// </summary>
public interface ICurrentUser
{
    /// <summary>L'identifiant de l'utilisateur (claim « sub » du jeton), ou null pour un appel anonyme.</summary>
    Guid? UserId { get; }

    bool IsAuthenticated { get; }
}
