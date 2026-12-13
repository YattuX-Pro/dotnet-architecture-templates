using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lab.Api.Common.Persistence;

public static class DbUpdateExceptionExtensions
{
    /// <summary>
    /// Vrai si l'écriture a été refusée par un index unique (code PostgreSQL 23505).
    /// Permet de traduire en 409 le cas où deux requêtes simultanées ont passé la même vérification.
    /// </summary>
    public static bool IsUniqueViolation(this DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
    }
}
