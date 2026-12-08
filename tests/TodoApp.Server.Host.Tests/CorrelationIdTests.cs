using TodoApp.Server.Host.Tests.Logging;

namespace TodoApp.Server.Host.Tests;

public sealed class CorrelationIdTests(HostFactory factory) : IClassFixture<HostFactory>
{
    [Fact]
    public async Task Response_HasCorrelationIdThatMatchesTheRequestsLogLines()
    {
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        string correlationId = Assert.Single(response.Headers.GetValues("X-Correlation-ID"));
        Assert.Matches("^[0-9a-f]{32}$", correlationId);
        Assert.Contains(factory.Logs.Entries, entry => entry.Properties.GetValueOrDefault("TraceId") == correlationId);
    }

    [Fact]
    public async Task EveryRequest_LogsMethodPathStatusAndDurationButNotTheQuery()
    {
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/live?probe=1", UriKind.Relative), TestContext.Current.CancellationToken);

        string correlationId = Assert.Single(response.Headers.GetValues("X-Correlation-ID"));
        CapturedLogEntry requestLine = Assert.Single(
            factory.Logs.Entries,
            entry => entry.Category.EndsWith("HttpLoggingMiddleware", StringComparison.Ordinal)
                && entry.Properties.GetValueOrDefault("TraceId") == correlationId);
        Assert.Equal("GET", requestLine.Properties.GetValueOrDefault("Method"));
        Assert.Equal("/health/live", requestLine.Properties.GetValueOrDefault("Path"));
        Assert.Equal("200", requestLine.Properties.GetValueOrDefault("StatusCode"));
        Assert.True(requestLine.Properties.ContainsKey("Duration"), "The request line records how long the request took.");
        Assert.DoesNotContain("probe=1", requestLine.AllText, StringComparison.Ordinal);
    }
}
