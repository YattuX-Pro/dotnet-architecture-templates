using System.Diagnostics;
using Lab.Api.Endpoints;
using Lab.Api.ExceptionHandlers;
using Lab.Api.Security;
using Lab.Application;
using Lab.Identity;
using Lab.Identity.Persistence.Initializers;
using Lab.Infrastructure;
using Lab.Infrastructure.Persistence.Initializers;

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
builder.Services.AddExceptionHandler<UnauthorizedExceptionHandler>(); // 401 identifiants refusés
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();    // 500
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddIdentityInfrastructure(builder.Configuration); // comptes (ASP.NET Core Identity) et émission des JWT
builder.Services.AddApiAuthentication();                           // validation des JWT entrants, ICurrentUser

var app = builder.Build();

// L'ordre des middlewares compte : chaque requête les traverse de haut en bas.
app.UseExceptionHandler();     // 1. toute exception plus bas devient un ProblemDetails
app.UseStatusCodePages();      // 2. les 401/403/404 sans corps reçoivent aussi un ProblemDetails
app.UseAuthentication();       // 3. qui appelle ? (lit et valide le jeton « Authorization: Bearer … »)
app.UseAuthorization();        // 4. a-t-il le droit ? (RequireAuthorization sur la route)

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.Services.MigrateDatabaseAsync();          // tables de l'application (schéma public)
    await app.Services.MigrateIdentityDatabaseAsync();  // tables des comptes (schéma identity)
}

app.MapHealthChecks("/health");
app.MapAuthEndpoints();
app.MapItemEndpoints();

await app.RunAsync();

// Rend Program visible pour WebApplicationFactory dans les tests d'intégration.
public partial class Program;
