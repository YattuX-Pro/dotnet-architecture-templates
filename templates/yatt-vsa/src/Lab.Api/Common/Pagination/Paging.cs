namespace Lab.Api.Common.Pagination;

/// <summary>Bornes communes à toutes les listes paginées : un client ne peut pas demander toute la table d'un coup.</summary>
public static class Paging
{
    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 100;
}
