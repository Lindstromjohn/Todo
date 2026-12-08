using Microsoft.Extensions.Logging;

namespace TodoApp.Server.Host.Tests.Logging;

/// <summary>One log entry as the app wrote it: everything a log line could contain, flattened to text.</summary>
internal sealed record CapturedLogEntry(
    string Category,
    LogLevel Level,
    string Message,
    IReadOnlyDictionary<string, string> Properties,
    string? ExceptionText)
{
    /// <summary>Message, properties (state and scopes) and exception together, for "does X appear anywhere" checks.</summary>
    public string AllText =>
        string.Join("\n", [Message, .. Properties.Select(pair => $"{pair.Key}={pair.Value}"), ExceptionText ?? ""]);
}
