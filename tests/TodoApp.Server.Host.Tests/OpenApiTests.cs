using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TodoApp.Server.Host.Tests;

public sealed class OpenApiTests(HostFactory factory) : IClassFixture<HostFactory>
{
    private static readonly Uri _documentUri = new("/openapi/v1.json", UriKind.Relative);

    [Fact]
    public async Task OpenApiDocument_IsServedInDevelopment()
    {
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(_documentUri, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string document = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("\"openapi\"", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenApiDocument_IsNotServedInProduction()
    {
        using WebApplicationFactory<Program> production = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using HttpClient client = production.CreateClient();

        HttpResponseMessage response = await client.GetAsync(_documentUri, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
