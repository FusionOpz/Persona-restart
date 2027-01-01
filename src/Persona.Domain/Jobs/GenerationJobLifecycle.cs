namespace Persona.Domain.Jobs;

/// <summary>
/// Allowed state transitions for <see cref="GenerationJobStatus"/>:
/// <c>Pending -&gt; Leased -&gt; Running -&gt; Succeeded | Failed | Cancelled</c>.
/// </summary>
/// <remarks>
/// Leased and Running jobs may return to Pending: an expired lease (worker crash or restart) or a retryable
/// failure re-queues the job so it is never stranded. Terminal states are final; a new attempt after a terminal
/// outcome must be a new job so history and provenance are never rewritten.
/// </remarks>
public static class GenerationJobLifecycle
{
    public static bool IsTerminal(GenerationJobStatus status) =>
        status is GenerationJobStatus.Succeeded or GenerationJobStatus.Failed or GenerationJobStatus.Cancelled;

    public static bool CanTransition(GenerationJobStatus from, GenerationJobStatus to) => (from, to) switch
    {
        (GenerationJobStatus.Pending, GenerationJobStatus.Leased) => true,
        (GenerationJobStatus.Pending, GenerationJobStatus.Cancelled) => true,

        (GenerationJobStatus.Leased, GenerationJobStatus.Running) => true,
        (GenerationJobStatus.Leased, GenerationJobStatus.Pending) => true,
        (GenerationJobStatus.Leased, GenerationJobStatus.Cancelled) => true,

        (GenerationJobStatus.Running, GenerationJobStatus.Succeeded) => true,
        (GenerationJobStatus.Running, GenerationJobStatus.Failed) => true,
        (GenerationJobStatus.Running, GenerationJobStatus.Cancelled) => true,
        (GenerationJobStatus.Running, GenerationJobStatus.Pending) => true,

        _ => false,
    };

    /// <exception cref="InvalidOperationException">The transition is not allowed.</exception>
    public static void EnsureCanTransition(GenerationJobStatus from, GenerationJobStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new InvalidOperationException($"Generation job cannot transition from {from} to {to}.");
        }
    }
}
