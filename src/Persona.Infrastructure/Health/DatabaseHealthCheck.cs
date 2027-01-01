using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Persona.Infrastructure.Persistence;

namespace Persona.Infrastructure.Health;

/// <summary>
/// Readiness check: PostgreSQL is configured, reachable and at the latest migration. Pending migrations make
/// the app not-ready because migrations are applied deliberately, never implicitly at startup.
/// </summary>
internal sealed class DatabaseHealthCheck(
    PersonaDbContext dbContext,
    IConfiguration configuration,
    ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    public const string Name = "database";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString(PersonaDbContext.ConnectionStringName)))
        {
            return HealthCheckResult.Unhealthy(
                $"Connection string 'ConnectionStrings:{PersonaDbContext.ConnectionStringName}' is not configured.");
        }

        try
        {
            if (!await dbContext.Database.CanConnectAsync(cancellationToken))
            {
                return HealthCheckResult.Unhealthy("PostgreSQL is not reachable with the configured connection string.");
            }

            var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            if (pending.Count > 0)
            {
                return HealthCheckResult.Unhealthy(
                    $"{pending.Count} pending migration(s). Apply them with 'dotnet ef database update' (see README).",
                    data: new Dictionary<string, object> { ["pendingMigrations"] = pending });
            }

            return HealthCheckResult.Healthy("PostgreSQL reachable; schema is up to date.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Details (host, port, server messages) go to server logs only.
            logger.LogWarning(ex, "Database readiness check failed.");
            return HealthCheckResult.Unhealthy("PostgreSQL check failed. See server logs for details.");
        }
    }
}
