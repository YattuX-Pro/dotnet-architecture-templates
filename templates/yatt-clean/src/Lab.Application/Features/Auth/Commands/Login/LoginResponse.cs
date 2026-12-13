namespace Lab.Application.Features.Auth.Commands.Login;

/// <summary>
/// Réponse de <see cref="LoginCommand"/>. Le client renvoie ensuite le jeton dans chaque requête :
/// <c>Authorization: Bearer &lt;AccessToken&gt;</c>.
/// </summary>
public sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt);
