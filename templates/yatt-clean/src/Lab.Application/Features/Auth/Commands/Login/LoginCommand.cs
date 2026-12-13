using System.Text;
using Lab.Application.Messaging.Interfaces;

namespace Lab.Application.Features.Auth.Commands.Login;

/// <summary>
/// Commande : échanger une adresse et un mot de passe contre un jeton d'accès (corps JSON de POST /auth/login).
/// C'est une commande et non une requête : elle modifie l'état (compteur d'échecs, verrouillage du compte).
/// </summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<LoginResponse>
{
    // Voir RegisterCommand : le mot de passe ne doit jamais apparaître dans ToString().
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Email = ").Append(Email).Append(", Password = ***");
        return true;
    }
}
