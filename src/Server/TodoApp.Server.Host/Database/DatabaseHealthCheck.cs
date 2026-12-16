using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace TodoApp.Server.Host.Database;

/// <summary>Readiness: can we open a connection and run a query? Part of <c>/health/ready</c>, never of <c>/health/live</c>.</summary>
internal sealed class DatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await using NpgsqlCommand probe = new("SELECT 1", connection);
            await probe.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (NpgsqlException exception)
        {
            // A boundary: an unreachable database is an expected state for readiness, not a crash.
            return HealthCheckResult.Unhealthy("The database is unreachable.", exception);
        }
    }
}
