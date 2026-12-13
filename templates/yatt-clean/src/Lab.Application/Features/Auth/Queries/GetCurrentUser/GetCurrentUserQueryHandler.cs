using Lab.Application.Authentication.Interfaces;
using Lab.Application.Messaging.Interfaces;
using Lab.Domain.Exceptions;

namespace Lab.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
/// Cas d'utilisation « lire mon profil ». Montre comment un handler apprend qui l'appelle :
/// il injecte <see cref="ICurrentUser"/>, sans jamais toucher au HttpContext ni au jeton.
/// </summary>
public sealed class GetCurrentUserQueryHandler(ICurrentUser currentUser, IIdentityService identityService)
    : IRequestHandler<GetCurrentUserQuery, GetCurrentUserResponse>
{
    public async Task<GetCurrentUserResponse> HandleAsync(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("Authentification requise.");

        // Le jeton peut survivre au compte (supprimé après l'émission du jeton) : on le signale par un 404.
        var user = await identityService.FindByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Utilisateur", userId);
        return new GetCurrentUserResponse(user.Id, user.Email, user.Roles);
    }
}
