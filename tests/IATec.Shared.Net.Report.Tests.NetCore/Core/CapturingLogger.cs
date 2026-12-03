namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using Microsoft.Extensions.Logging;
/// <summary>Logger test double that records every entry.</summary>
internal sealed class CapturingLogger<T> : ILogger<T>
{
    public List<LogEntry> Entries { get; } = [];
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        Entries.Add(new LogEntry(logLevel, eventId.Id, formatter(state, exception), exception));
    }
    public sealed record LogEntry(LogLevel Level, int EventId, string Message, Exception? Exception);
}
