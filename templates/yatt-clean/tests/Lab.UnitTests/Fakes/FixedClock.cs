namespace Lab.UnitTests.Fakes;

/// <summary>
/// Horloge figée pour rendre les dates prévisibles dans les tests.
/// </summary>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
