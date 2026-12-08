using System.Text;

namespace TodoApp.Server.Host.Tests;

/// <summary>NFR-07 / ADR-0018: note and todo content must never reach the server logs.</summary>
public sealed class ContentFreeLoggingTests(HostFactory factory) : IClassFixture<HostFactory>
{
    // A unique string that stands in for user content; it must not appear anywhere in the logs.
    private static readonly string _marker = $"CONTENT-MARKER-{Guid.NewGuid():N}";

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/does-not-exist")]
    public async Task RequestContent_NeverAppearsInLogs(string path)
    {
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(HttpMethod.Post, new Uri($"{path}?text={_marker}", UriKind.Relative))
        {
            Content = new StringContent($$"""{ "title": "{{_marker}}" }""", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-Note-Title", _marker);

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.NotEmpty(factory.Logs.Entries);
        Assert.DoesNotContain(factory.Logs.Entries, entry => entry.AllText.Contains(_marker, StringComparison.Ordinal));
    }
}
