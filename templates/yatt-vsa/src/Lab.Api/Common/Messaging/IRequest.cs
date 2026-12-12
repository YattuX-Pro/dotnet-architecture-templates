namespace Lab.Api.Common.Messaging;

/// <summary>
/// Marque un message envoyé à une slice : une commande (qui modifie) ou une requête (qui lit).
/// <typeparamref name="TResponse"/> est le type de la réponse attendue. Chaque message a un seul
/// handler (<see cref="IRequestHandler{TRequest, TResponse}"/>).
/// </summary>
public interface IRequest<out TResponse>;
