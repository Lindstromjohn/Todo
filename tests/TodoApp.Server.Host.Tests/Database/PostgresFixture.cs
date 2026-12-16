using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TodoApp.Server.Host.Tests.Database.PostgresFixture))]

namespace TodoApp.Server.Host.Tests.Database;

/// <summary>One real PostgreSQL in Docker for the whole test run (Testcontainers). Tests keep their data apart themselves.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    // Pinned by digest so every run uses the same image; bump deliberately (docs/dependencies.md).
    private const string Image = "postgres:18.7-trixie@sha256:64c8b0d31e4ab6ea665e8426ea406a94bf52de3c05b3a4a8bf713704eefa9328";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
