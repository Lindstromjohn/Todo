using Microsoft.AspNetCore.Mvc.Testing;

namespace TodoApp.Server.Host.Tests.Database;

public sealed class DatabaseConfigurationTests(HostFactory factory) : IClassFixture<HostFactory>
{
    [Fact]
    public void Startup_WithoutConnectionString_FailsNamingTheSetting()
    {
        using WebApplicationFactory<Program> unconfigured =
            factory.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:TodoApp", ""));

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => unconfigured.CreateClient());

        Assert.Contains("ConnectionStrings:TodoApp", exception.Message, StringComparison.Ordinal);
    }
}
