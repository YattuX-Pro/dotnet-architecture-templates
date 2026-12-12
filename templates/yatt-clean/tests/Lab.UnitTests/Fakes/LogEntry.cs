using Microsoft.Extensions.Logging;

namespace Lab.UnitTests.Fakes;

/// <summary>
/// Une ligne de log capturée par <see cref="FakeLogger{T}"/>.
/// </summary>
internal sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);
