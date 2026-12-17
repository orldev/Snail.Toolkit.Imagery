using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>Keeps every line the client logs, in its order.</summary>
internal sealed class RecordedLog : ILogger<ImageryClient>
{
    public List<(LogLevel Level, string Text)> Lines { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Lines.Add((logLevel, formatter(state, exception)));
}
