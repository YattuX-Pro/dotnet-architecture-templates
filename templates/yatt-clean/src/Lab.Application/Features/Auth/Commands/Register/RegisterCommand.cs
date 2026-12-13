using System.Text;
using Lab.Application.Messaging.Interfaces;

namespace Lab.Application.Features.Auth.Commands.Register;

/// <summary>
/// Commande : créer un compte (corps JSON de POST /auth/register). Traitée par <see cref="RegisterCommandHandler"/>.
/// </summary>
public sealed record RegisterCommand(string Email, string Password) : IRequest<RegisterResponse>
{
    // Un record affiche toutes ses propriétés dans ToString() : le mot de passe finirait dans un log
    // au premier « logger.LogInformation("{Command}", command) ». On le masque.
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Email = ").Append(Email).Append(", Password = ***");
        return true;
    }
}
