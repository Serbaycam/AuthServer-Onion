using AuthServer.Identity.Persistence.Context;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AuthServer.Identity.API.Health;

public sealed class DatabaseReadinessHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("Database connection verified.")
                : HealthCheckResult.Unhealthy("Database unreachable.");
        }
        catch
        {
            // Never expose connection details or raw driver exceptions in readiness output.
            return HealthCheckResult.Unhealthy("Database unreachable.");
        }
    }
}
