using FluentValidation;
using FluentValidation.Results;
using Lab.Application.Authentication.Interfaces;
using Lab.Application.Messaging.Interfaces;
using Lab.Domain.Exceptions;

namespace Lab.Application.Features.Auth.Commands.Register;

/// <summary>
/// Cas d'utilisation « créer un compte ». Il ne connaît qu'<see cref="IIdentityService"/> et traduit
/// les échecs attendus en erreurs que l'API sait déjà afficher :
/// adresse déjà utilisée → <see cref="ConflictException"/> (409) ;
/// mot de passe trop faible → <see cref="ValidationException"/> sur le champ Password (400).
/// </summary>
public sealed class RegisterCommandHandler(IIdentityService identityService)
    : IRequestHandler<RegisterCommand, RegisterResponse>
{
    public async Task<RegisterResponse> HandleAsync(RegisterCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var email = request.Email.Trim();
        var result = await identityService.RegisterAsync(email, request.Password, cancellationToken);

        if (result.EmailAlreadyUsed)
        {
            throw new ConflictException($"Un compte existe déjà pour l'adresse « {email} ».");
        }

        if (result.PasswordErrors.Count > 0)
        {
            throw new ValidationException(result.PasswordErrors
                .Select(error => new ValidationFailure(nameof(RegisterCommand.Password), error)));
        }

        var user = result.User ?? throw new InvalidOperationException("La création du compte n'a renvoyé ni utilisateur ni erreur.");
        return new RegisterResponse(user.Id, user.Email);
    }
}
