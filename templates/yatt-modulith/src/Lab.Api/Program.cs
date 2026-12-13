using System.Diagnostics;
using Lab.Api.ExceptionHandlers;
using Lab.Api.Observability;
using Lab.Api.RateLimiting;
using Lab.Api.Security;
using Lab.Modules.Catalog;
using Lab.Modules.Orders;
using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using Lab.Shared.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Traces, métriques et logs OpenTelemetry (exportés seulement si OTEL_EXPORTER_OTLP_ENDPOINT est défini).
builder.AddObservability();

builder.Services.AddOpenApi();
// Toutes les erreurs sortent au même format, ProblemDetails (RFC 9457), avec deux informations en plus :
// - instance : la requête qui a échoué, par exemple « GET /orders/0190... » ;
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
builder.Services.AddSecurity(builder.Configuration);   // JWT et CORS ; chaque module déclare ses politiques
builder.Services.AddApiRateLimiting();                 // 429 au-delà de RateLimiting:PermitLimit
builder.Services.AddMessaging();

// Les modules : chacun enregistre sa base (son schéma, ses migrations, son outbox), ses handlers, ses validateurs,
// ses endpoints, ses handlers d'événements et ses permissions. Pour ajouter un module, ajoutez son projet et une ligne ici.
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddOrdersModule(builder.Configuration);

var app = builder.Build();

// L'ordre des middlewares compte : chaque requête les traverse de haut en bas.
app.UseExceptionHandler();     // 1. toute exception plus bas devient un ProblemDetails
app.UseStatusCodePages();      // 2. les 401/403/404 sans corps reçoivent aussi un ProblemDetails
app.UseCors();                 // 3. avant l'authentification : une requête preflight n'a pas de jeton
app.UseAuthentication();       // 4. qui appelle ?
app.UseAuthorization();        // 5. a-t-il le droit ?
app.UseRateLimiter();          // 6. après l'authentification, pour limiter par utilisateur et non par IP

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.Services.MigrateModuleDatabasesAsync();
}

app.MapHealthEndpoints();      // /health/live et /health/ready
// Branche la route de chaque slice de chaque module.
app.MapEndpoints();

await app.RunAsync();

// Rend Program visible pour WebApplicationFactory dans les tests d'intégration.
public partial class Program;
