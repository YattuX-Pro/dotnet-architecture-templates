namespace Lab.Domain.Exceptions;

/// <summary>
/// L'appelant n'est pas authentifié, ou ses identifiants sont faux. L'API la traduit en réponse 401
/// au format ProblemDetails. Le message reste volontairement vague : il ne dit jamais si c'est l'adresse
/// ou le mot de passe qui est faux, pour ne pas aider à deviner les comptes existants.
/// </summary>
public sealed class UnauthorizedException(string message) : Exception(message);
