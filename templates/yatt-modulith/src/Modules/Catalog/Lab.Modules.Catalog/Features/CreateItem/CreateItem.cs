using FluentValidation;
using Lab.Modules.Catalog.Domain;
using Lab.Modules.Catalog.Persistence;
using Lab.Shared.Endpoints;
using Lab.Shared.Exceptions;
using Lab.Shared.Messaging;
using Lab.Shared.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Lab.Modules.Catalog.Features.CreateItem;

// Slice « créer un élément » : tout ce qui la concerne est dans ce fichier, de la route HTTP à la base.
// Elle ne dépend d'aucune autre slice ; ce qui est partagé dans le module vit dans Domain/.

/// <summary>Corps JSON de <c>POST /catalog/items</c>.</summary>
internal sealed record CreateItemCommand(string Title) : IRequest<CreateItemResponse>;

/// <summary>L'élément créé. L'entité du domaine ne sort jamais de la slice.</summary>
internal sealed record CreateItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt);

/// <summary>
/// Règles de forme, vérifiées par ValidationBehavior avant le handler : toutes les erreurs d'un coup, champ par champ.
/// L'entité <see cref="Item"/> garde ses propres règles : le domaine reste protégé même sans ce validateur.
/// </summary>
internal sealed class CreateItemValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(Item.TitleMaxLength).WithMessage($"Le titre ne doit pas dépasser {Item.TitleMaxLength} caractères.");
    }
}

/// <summary>
/// Crée l'élément avec <see cref="CatalogDbContext"/>, sans dépôt intermédiaire.
/// Deux éléments ne peuvent pas porter le même titre : sinon <see cref="ConflictException"/> (409),
/// y compris quand deux requêtes arrivent en même temps (l'index unique de la base a le dernier mot).
/// </summary>
internal sealed class CreateItemHandler(CatalogDbContext db, TimeProvider clock) : IRequestHandler<CreateItemCommand, CreateItemResponse>
{
    public async Task<CreateItemResponse> HandleAsync(CreateItemCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = Item.Create(request.Title, clock.GetUtcNow());
        // Vérification rapide, pour le cas courant : un message clair sans aller jusqu'à l'écriture.
        if (await db.Items.AnyAsync(existing => existing.Title == item.Title, cancellationToken))
        {
            throw DuplicateTitle(item.Title);
        }

        db.Items.Add(item);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Une requête simultanée a créé le même titre entre la vérification et l'écriture : l'index unique a tranché.
            throw DuplicateTitle(item.Title);
        }

        return new CreateItemResponse(item.Id, item.Title, item.CreatedAt);
    }

    private static ConflictException DuplicateTitle(string title) =>
        new($"Un élément porte déjà le titre « {title} ».");
}

/// <summary>
/// <c>POST /catalog/items</c> : 201 avec l'élément créé et son adresse.
/// Réservé aux jetons qui portent le scope <c>catalog:write</c> : 401 sans jeton, 403 sans le scope.
/// </summary>
internal sealed class CreateItemEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/catalog/items", async (CreateItemCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var item = await sender.SendAsync(command, cancellationToken);
                return TypedResults.Created($"/catalog/items/{item.Id}", item);
            })
            .WithName("CreateItem")
            .WithTags("Catalog")
            .RequireAuthorization(CatalogPermissions.Write)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
}
