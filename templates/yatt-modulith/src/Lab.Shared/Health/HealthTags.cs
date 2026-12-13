namespace Lab.Shared.Health;

public static class HealthTags
{
    /// <summary>
    /// Étiquette des vérifications qui conditionnent la sonde <c>/health/ready</c> (bases des modules, etc.).
    /// Une vérification sans cette étiquette n'influence aucune sonde.
    /// </summary>
    public const string Ready = "ready";
}
