using System.Diagnostics;
using Lab.Api.Common.Endpoints;
using Lab.Api.Common.ExceptionHandlers;
using Lab.Api.Common.Messaging;
using Lab.Api.Common.Persistence;
using Lab.Api.Common.Persistence.Initializers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
// Toutes les erreurs sortent au même format, ProblemDetails (RFC 9457), avec deux informations en plus :
// - instance : la requête qui a échoué, par exemple « GET /items/0190... » ;
// - traceId : l'identifiant de la requête, écrit aussi dans les logs, pour retrouver la ligne qui explique l'erreur.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var request = context.HttpContext.Request;
    context.ProblemDetails.Instance ??= $"{request.Method} {request.Path}";
    context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
});

// Un gestionnaire par type d'erreur, essayés dans cet ordre ; le premier qui reconnaît l'exception répond.
// UnhandledExceptionHandler, en dernier, attrape tout le reste : 500 sans aucun détail technique.
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();   // 400 + erreurs par champ
builder.Services.AddExceptionHandler<DomainExceptionHandler>();       // 400 règle métier
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();     // 404
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();     // 409
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();    // 500
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddMessaging();
builder.Services.AddEndpoints();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.Services.EnsureDatabaseCreatedAsync();
}

app.MapHealthChecks("/health");
// Branche la route de chaque slice (chaque classe IEndpoint de Features/).
app.MapEndpoints();

await app.RunAsync();

// Rend Program visible pour WebApplicationFactory dans les tests d'intégration.
public partial class Program;
