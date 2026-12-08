using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace TodoApp.Server.Host.Health;

/// <summary>
/// <c>/health/live</c>: the process is running (no checks). <c>/health/ready</c>: the server can take traffic
/// (runs every check tagged <see cref="ReadyTag"/>; the database check arrives in 2a.3b). ADR-0018.
/// </summary>
internal static class HealthEndpoints
{
    public const string ReadyTag = "ready";

    public static IServiceCollection AddHealth(this IServiceCollection services)
    {
        services.AddHealthChecks();
        return services;
    }

    public static WebApplication MapHealthEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        return app;
    }
}
