using Lab.Api.Common.Messaging;

namespace Lab.Api.Features.Items.CreateItem;

/// <summary>Corps JSON de <c>POST /items</c> : la commande qui crée un élément.</summary>
public sealed record CreateItemCommand(string Title) : IRequest<CreateItemResponse>;
