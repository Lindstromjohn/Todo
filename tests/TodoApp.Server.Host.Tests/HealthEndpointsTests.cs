using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TodoApp.Server.Host.Tests;

public sealed class HealthEndpointsTests(HostFactory factory) : IClassFixture<HostFactory>
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task GetHealth_ReturnsHealthy(string path)
    {
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task GetReady_WhenDatabaseUnreachable_ReturnsUnhealthy()
    {
        // Port 1 on localhost refuses connections immediately.
        using WebApplicationFactory<Program> unreachable = factory.WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:TodoApp", "Host=127.0.0.1;Port=1;Username=x;Password=x;Timeout=2"));
        using HttpClient client = unreachable.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetLive_WhenDatabaseUnreachable_StillReturnsHealthy()
    {
        using WebApplicationFactory<Program> unreachable = factory.WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:TodoApp", "Host=127.0.0.1;Port=1;Username=x;Password=x;Timeout=2"));
        using HttpClient client = unreachable.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
