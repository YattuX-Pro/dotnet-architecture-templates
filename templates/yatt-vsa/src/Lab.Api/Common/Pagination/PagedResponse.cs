namespace Lab.Api.Common.Pagination;

/// <summary>
/// Une page de résultats, avec de quoi construire la navigation côté client.
/// </summary>
/// <param name="Items">Les éléments de la page.</param>
/// <param name="Page">Numéro de la page, à partir de 1.</param>
/// <param name="PageSize">Taille demandée.</param>
/// <param name="TotalCount">Nombre total d'éléments, toutes pages confondues.</param>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasNextPage => Page < TotalPages;
}
