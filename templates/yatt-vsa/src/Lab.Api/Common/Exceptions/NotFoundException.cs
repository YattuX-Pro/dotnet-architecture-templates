namespace Lab.Api.Common.Exceptions;

/// <summary>
/// La ressource demandée n'existe pas (par exemple un élément introuvable).
/// L'API la traduit en réponse 404 au format ProblemDetails.
/// </summary>
public sealed class NotFoundException(string resourceName, object key)
    : Exception($"{resourceName} « {key} » est introuvable.")
{
    public string ResourceName { get; } = resourceName;

    public object Key { get; } = key;
}
