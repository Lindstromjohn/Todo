using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace TodoApp.Server.Host.Tests.Logging;

/// <summary>
/// A logger provider for tests that records every entry the app writes, including the scopes
/// (TraceId, RequestPath, ...) that the JSON console logger would print.
/// </summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly ConcurrentQueue<CapturedLogEntry> _entries = new();
    private IExternalScopeProvider _scopeProvider = new LoggerExternalScopeProvider();

    public IReadOnlyCollection<CapturedLogEntry> Entries => _entries;

    public ILogger CreateLogger(string categoryName)
    {
        return new CapturingLogger(categoryName, this);
    }

    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        _scopeProvider = scopeProvider;
    }

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string category, CapturingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return provider._scopeProvider.Push(state);
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel != LogLevel.None;
        }

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Dictionary<string, string> properties = [];
            AddProperties(properties, state);
            provider._scopeProvider.ForEachScope((scope, collected) => AddProperties(collected, scope), properties);

            provider._entries.Enqueue(
                new CapturedLogEntry(category, logLevel, formatter(state, exception), properties, exception?.ToString()));
        }

        // Structured state and scopes are lists of key/value pairs (e.g. TraceId → "846a…"); anything else is kept as text.
        private static void AddProperties(Dictionary<string, string> properties, object? stateOrScope)
        {
            if (stateOrScope is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (KeyValuePair<string, object?> pair in pairs)
                {
                    properties[pair.Key] = pair.Value?.ToString() ?? "";
                }
            }
            else if (stateOrScope is not null)
            {
                properties[$"scope{properties.Count}"] = stateOrScope.ToString() ?? "";
            }
        }
    }
}
