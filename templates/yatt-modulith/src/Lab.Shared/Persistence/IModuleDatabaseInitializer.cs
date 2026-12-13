namespace Lab.Shared.Persistence;

/// <summary>Crée les tables d'un module si son schéma n'existe pas encore (développement uniquement).</summary>
public interface IModuleDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken);
}
