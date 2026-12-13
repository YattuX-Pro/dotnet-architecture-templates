namespace Lab.Api.Features.Items.GetItem;

/// <summary>L'élément demandé.</summary>
public sealed record GetItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);
