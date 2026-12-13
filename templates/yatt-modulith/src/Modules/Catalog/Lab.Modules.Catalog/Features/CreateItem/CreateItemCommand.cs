using Lab.Shared.Messaging;

namespace Lab.Modules.Catalog.Features.CreateItem;

/// <summary>Corps JSON de <c>POST /catalog/items</c>.</summary>
internal sealed record CreateItemCommand(string Title) : IRequest<CreateItemResponse>;
