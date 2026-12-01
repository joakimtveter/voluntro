using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Voluntro.Testing;

/// <summary>One log call, as <see cref="LogCapture"/> recorded it.</summary>
public sealed record LogEntry(string Category, LogLevel Level, string Message, Exception? Exception);

/// <summary>
/// Collects what is logged, so a test can check it. Register it on a host with
/// <c>services.AddSingleton&lt;ILoggerProvider&gt;(logs)</c>.
/// </summary>
/// <param name="categoryPrefix">
/// Only categories that start with this are recorded, e.g. a namespace, so a test can count entries without the
/// framework's own logs getting in the way. Null records every category.
/// </param>
public sealed class LogCapture(string? categoryPrefix = null) : ILoggerProvider
{
    public ConcurrentQueue<LogEntry> Entries { get; } = new();

    /// <summary>The formatted messages, in the order they were logged.</summary>
    public IEnumerable<string> Messages => Entries.Select(entry => entry.Message);

    public ILogger CreateLogger(string categoryName) =>
        categoryPrefix is null || categoryName.StartsWith(categoryPrefix, StringComparison.Ordinal)
            ? new Logger(categoryName, Entries)
            : NullLogger.Instance;

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<LogEntry> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            entries.Enqueue(new LogEntry(category, logLevel, formatter(state, exception), exception));
        }
    }
}
