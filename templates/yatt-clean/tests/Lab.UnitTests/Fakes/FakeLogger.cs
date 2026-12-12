using Microsoft.Extensions.Logging;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Faux logger : garde en mémoire chaque ligne écrite, pour vérifier ce qu'un comportement journalise.
/// </summary>
internal sealed class FakeLogger<T> : ILogger<T>
{
    public List<LogEntry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
    }
}
