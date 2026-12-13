using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Helpers;

internal static class TestResultExtensions
{
    /// <summary>
    /// Liste les types en échec, pour un message d'erreur lisible.
    /// </summary>
    public static string FailingTypesMessage(this NetArchTest.Rules.TestResult result) =>
        string.Join(", ", result.FailingTypeNames ?? []);
}
