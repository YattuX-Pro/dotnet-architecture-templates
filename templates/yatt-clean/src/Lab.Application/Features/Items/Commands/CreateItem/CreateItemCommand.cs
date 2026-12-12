using Lab.Application.Messaging.Interfaces;

namespace Lab.Application.Features.Items.Commands.CreateItem;

/// <summary>
/// Commande : créer un élément (corps JSON de POST /items). Elle modifie l'état et renvoie
/// l'élément créé. Traitée par <see cref="CreateItemCommandHandler"/>.
/// </summary>
public sealed record CreateItemCommand(string Title) : IRequest<CreateItemResponse>;
