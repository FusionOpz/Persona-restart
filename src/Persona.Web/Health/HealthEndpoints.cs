using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Persona.Infrastructure;

namespace Persona.Web.Health;

internal static class HealthEndpoints
{
    public const string LivenessPath = "/health";
    public const string ReadinessPath = "/health/ready";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// <c>/health</c> is liveness (process is serving requests; no dependencies). <c>/health/ready</c> is
    /// readiness (PostgreSQL reachable and migrated). Inference providers are intentionally excluded: Persona
    /// must keep running and report errors when KoboldCpp or Ollama is offline.
    /// </summary>
    public static IEndpointRouteBuilder MapPersonaHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks(LivenessPath, new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = WriteResponseAsync,
        });

        endpoints.MapHealthChecks(ReadinessPath, new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(DependencyInjection.ReadinessTag),
            ResponseWriter = WriteResponseAsync,
        });

        return endpoints;
    }

    // Exceptions and check data are never serialized; descriptions are written to be safe for display.
    private static Task WriteResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var body = new HealthResponse(
            report.Status.ToString(),
            Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            [.. report.Entries.Select(entry => new HealthEntryResponse(
                entry.Key,
                entry.Value.Status.ToString(),
                entry.Value.Description,
                Math.Round(entry.Value.Duration.TotalMilliseconds, 1)))]);

        return JsonSerializer.SerializeAsync(context.Response.Body, body, SerializerOptions, context.RequestAborted);
    }

    private sealed record HealthResponse(string Status, double TotalDurationMs, IReadOnlyList<HealthEntryResponse> Checks);

    private sealed record HealthEntryResponse(string Name, string Status, string? Description, double DurationMs);
}
