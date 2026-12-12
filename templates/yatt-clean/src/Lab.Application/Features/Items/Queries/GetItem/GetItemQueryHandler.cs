using Lab.Application.Messaging.Interfaces;
using Lab.Domain.Abstractions;
using Lab.Domain.Exceptions;
using Lab.Domain.Items.Entities;
using Mapster;

namespace Lab.Application.Features.Items.Queries.GetItem;

/// <summary>
/// Cas d'utilisation « lire un élément » : lecture seule, aucun enregistrement.
/// Un élément introuvable n'est pas une réponse vide : c'est une erreur typée, <see cref="NotFoundException"/>,
/// que l'API transforme en 404.
/// </summary>
public sealed class GetItemQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetItemQuery, GetItemResponse>
{
    public async Task<GetItemResponse> HandleAsync(GetItemQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await unitOfWork.Items.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), request.Id);
        return item.Adapt<GetItemResponse>();
    }
}
