using Lab.Application.Features.Auth.Commands.Login;
using Lab.Application.Features.Auth.Commands.Register;
using Lab.Application.Features.Auth.Queries.GetCurrentUser;
using Lab.Application.Messaging.Interfaces;

namespace Lab.Api.Endpoints;

// Comme ItemEndpoints : chaque route envoie un message par ISender, et c'est tout.
internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth");

        // Ouvert à tous : on ne peut pas exiger un jeton pour créer le compte qui permettra d'en obtenir un.
        group.MapPost("/register", async (RegisterCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var user = await sender.SendAsync(command, cancellationToken);
            return TypedResults.Created((string?)null, user);
        });

        group.MapPost("/login", async (LoginCommand command, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.SendAsync(command, cancellationToken)));

        // RequireAuthorization : sans jeton valide, le middleware répond 401 avant même d'appeler le handler.
        group.MapGet("/me", async (ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.SendAsync(new GetCurrentUserQuery(), cancellationToken)))
            .RequireAuthorization();

        return app;
    }
}
