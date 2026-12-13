using Lab.Application.Authentication.Interfaces;
using Lab.Application.Messaging.Interfaces;
using Lab.Domain.Exceptions;

namespace Lab.Application.Features.Auth.Commands.Login;

/// <summary>
/// Cas d'utilisation « se connecter » : vérifie les identifiants avec <see cref="IIdentityService"/>,
/// puis demande un jeton à <see cref="ITokenService"/>. Identifiants faux ou compte verrouillé :
/// même réponse 401, même message, pour ne rien révéler.
/// </summary>
public sealed class LoginCommandHandler(IIdentityService identityService, ITokenService tokenService)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    public const string InvalidCredentialsMessage = "Adresse e-mail ou mot de passe incorrect.";

    public async Task<LoginResponse> HandleAsync(LoginCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await identityService.CheckCredentialsAsync(request.Email.Trim(), request.Password, cancellationToken)
            ?? throw new UnauthorizedException(InvalidCredentialsMessage);

        var token = tokenService.CreateAccessToken(user);
        return new LoginResponse(token.Value, "Bearer", token.ExpiresAt);
    }
}
