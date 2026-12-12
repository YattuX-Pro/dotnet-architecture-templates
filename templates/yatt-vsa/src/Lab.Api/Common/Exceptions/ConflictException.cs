namespace Lab.Api.Common.Exceptions;

/// <summary>
/// La demande est correcte mais entre en conflit avec l'état actuel des données
/// (par exemple un titre déjà utilisé). L'API la traduit en réponse 409 au format ProblemDetails.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
