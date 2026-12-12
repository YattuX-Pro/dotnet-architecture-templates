namespace Lab.Application.Messaging.Interfaces;

/// <summary>
/// Marque un message envoyé à l'Application : une commande (qui modifie) ou une requête (qui lit).
/// <typeparamref name="TResponse"/> est le type de la réponse attendue. Chaque message a un seul
/// handler (<see cref="IRequestHandler{TRequest, TResponse}"/>).
/// </summary>
public interface IRequest<out TResponse>;
