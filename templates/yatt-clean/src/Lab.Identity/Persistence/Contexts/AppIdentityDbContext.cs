using Lab.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lab.Identity.Persistence.Contexts;

/// <summary>
/// Le DbContext d'ASP.NET Core Identity : comptes, rôles, claims. Il partage la base de l'application
/// mais vit dans son propre schéma PostgreSQL, « identity », avec sa propre table d'historique des migrations.
/// Ainsi les deux contextes évoluent séparément : une migration de l'un ne touche jamais les tables de l'autre.
/// </summary>
public sealed class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public const string Schema = "identity";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // crée le modèle d'Identity (AspNetUsers, AspNetRoles…) : à appeler en premier
        builder.HasDefaultSchema(Schema);
    }
}
