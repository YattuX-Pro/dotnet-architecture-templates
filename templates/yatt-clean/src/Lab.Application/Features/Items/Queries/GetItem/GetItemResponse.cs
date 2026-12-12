namespace Lab.Application.Features.Items.Queries.GetItem;

/// <summary>
/// Réponse de <see cref="GetItemQuery"/>. Elle appartient à cette requête seule : elle peut évoluer
/// (ajouter un champ calculé, en retirer un) sans toucher à la commande de création.
/// Mapster la remplit tout seul depuis Item : les propriétés portent les mêmes noms.
/// </summary>
public sealed record GetItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
