namespace Lab.Application.Features.Auth.Commands.Register;

/// <summary>Réponse de <see cref="RegisterCommand"/> : le compte créé. Aucun jeton : on se connecte ensuite.</summary>
public sealed record RegisterResponse(Guid Id, string Email);
