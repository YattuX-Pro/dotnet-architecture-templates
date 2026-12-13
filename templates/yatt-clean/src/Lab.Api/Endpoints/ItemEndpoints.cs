using Lab.Application.Features.Items.Commands.CreateItem;
using Lab.Application.Features.Items.Queries.GetItem;
using Lab.Application.Messaging.Interfaces;

namespace Lab.Api.Endpoints;

// Les endpoints ne connaissent que ISender : ils envoient un message (commande ou requête)
// et le pipeline (journalisation...) puis le bon handler s'en occupent.
internal static class ItemEndpoints
{
    public static IEndpointRouteBuilder MapItemEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/items").WithTags("Items");

        group.MapPost("/", async (CreateItemCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var item = await sender.SendAsync(command, cancellationToken);
            return TypedResults.Created($"/items/{item.Id}", item);
        })
        // Écrire demande d'être connecté (401 sans jeton valide) ; lire reste ouvert à tous.
        .RequireAuthorization();

        // Pas de « if (item is null) » ici : un élément introuvable lève NotFoundException,
        // et NotFoundExceptionHandler répond 404. L'endpoint ne décrit que le cas qui marche.
        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var item = await sender.SendAsync(new GetItemQuery(id), cancellationToken);
            return TypedResults.Ok(item);
        });

        return app;
    }
}
