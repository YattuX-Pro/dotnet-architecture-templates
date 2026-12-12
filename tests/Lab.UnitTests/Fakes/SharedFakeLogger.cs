using Microsoft.Extensions.Logging;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Faux logger enregistré pour tous les types (ILogger&lt;T&gt; ouvert) : il écrit dans un seul
/// <see cref="FakeLogger{T}"/> partagé, que le test peut lire quel que soit T.
/// </summary>
internal sealed class SharedFakeLogger<T>(FakeLogger<object> inner) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => inner.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => inner.IsEnabled(logLevel);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        inner.Log(logLevel, eventId, state, exception, formatter);
}
