namespace Lab.Api.Common.Exceptions;

/// <summary>
/// Violation d'une règle métier. L'API la traduit en réponse 400 au format ProblemDetails.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
