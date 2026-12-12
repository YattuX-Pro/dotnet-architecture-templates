namespace Lab.Application.Features.Items.Commands.CreateItem;

/// <summary>
/// Réponse de <see cref="CreateItemCommand"/>. L'entité du domaine ne sort jamais de l'Application.
/// Mapster la remplit tout seul depuis Item : les propriétés portent les mêmes noms.
/// </summary>
public sealed record CreateItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
