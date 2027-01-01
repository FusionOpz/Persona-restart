namespace Persona.Domain.Jobs;

/// <summary>
/// Lifecycle states of a durable generation job (avatar images, scene images and other long-running inference).
/// See docs/adr/0004-durable-generation-jobs.md.
/// </summary>
public enum GenerationJobStatus
{
    /// <summary>Queued and waiting for a worker to claim it.</summary>
    Pending = 0,

    /// <summary>Claimed by a worker under a time-limited lease; work has not started yet.</summary>
    Leased = 1,

    /// <summary>The worker is invoking the provider.</summary>
    Running = 2,

    /// <summary>Terminal: output was produced, validated and stored.</summary>
    Succeeded = 3,

    /// <summary>Terminal: retries were exhausted or the failure is not retryable.</summary>
    Failed = 4,

    /// <summary>Terminal: cancelled by the owner or by policy.</summary>
    Cancelled = 5,
}
