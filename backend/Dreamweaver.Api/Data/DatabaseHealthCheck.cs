using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Dreamweaver.Api.Data;

/// <summary>Used by GET /api/health (and the Docker healthcheck): healthy when the database answers.</summary>
public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Can't reach the database.");
}
