using Npgsql;
using TodoApp.Server.Host.Health;
using TodoApp.Server.Host.Transactions;

namespace TodoApp.Server.Host.Database;

/// <summary>The PostgreSQL connection pool, the per-request unit of work and the readiness check (ADR-0008, ADR-0016).</summary>
internal static class DatabaseExtensions
{
    public const string ConnectionStringName = "TodoApp";

    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        // One data source (= connection pool) for the whole app. The connection string is read when it is first
        // created, so every configuration source (environment variables, test settings) has been loaded by then.
        services.AddSingleton(provider => NpgsqlDataSource.Create(ReadConnectionString(provider.GetRequiredService<IConfiguration>())));
        services.AddScoped<UnitOfWork>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [HealthEndpoints.ReadyTag]);
        return services;
    }

    /// <summary>Creates the data source now, so a missing connection string stops the server at startup, not at the first request.</summary>
    public static WebApplication EnsureDatabaseConfigured(this WebApplication app)
    {
        app.Services.GetRequiredService<NpgsqlDataSource>();
        return app;
    }

    private static string ReadConnectionString(IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} is not configured. "
                + $"Set the environment variable ConnectionStrings__{ConnectionStringName} to a PostgreSQL connection string.");
        }

        return connectionString;
    }
}
