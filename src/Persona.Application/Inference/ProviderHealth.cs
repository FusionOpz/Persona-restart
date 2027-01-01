namespace Persona.Application.Inference;

/// <summary>
/// Capabilities a provider reports about itself. Reported capabilities are not proof that a workflow works;
/// live smoke tests verify actual behavior (see docs/PHASED_MILESTONE_PLAN.md).
/// </summary>
[Flags]
public enum ProviderCapabilities
{
    None = 0,
    TextGeneration = 1 << 0,
    ImageGeneration = 1 << 1,
    Embeddings = 1 << 2,
    Vision = 1 << 3,
}

public enum ProviderStatus
{
    /// <summary>Not enabled in configuration. Optional providers (Ollama) are disabled by default.</summary>
    Disabled,

    /// <summary>Reachable and answered the diagnostic probe with a valid response.</summary>
    Available,

    /// <summary>Reachable, but a capability Persona routes to it is missing (for example, no model loaded).</summary>
    Degraded,

    /// <summary>Enabled but not reachable or answered with an invalid response.</summary>
    Unavailable,
}

/// <summary>
/// Result of a read-only diagnostic probe. Contains no secrets or endpoint URLs so it is safe to display.
/// </summary>
public sealed record ProviderHealthReport(
    string ProviderName,
    ProviderStatus Status,
    ProviderCapabilities Capabilities,
    DateTimeOffset CheckedAt,
    string? Version = null,
    string? TextModel = null,
    InferenceErrorCategory? ErrorCategory = null,
    string? Detail = null);

/// <summary>
/// Read-only diagnostic probe for an inference provider. Implementations must not trigger generation.
/// </summary>
public interface IProviderHealthCheck
{
    string ProviderName { get; }

    Task<ProviderHealthReport> CheckAsync(CancellationToken cancellationToken);
}
