namespace Persona.Application.Inference;

public static class InferenceProviderNames
{
    public const string KoboldCpp = "KoboldCpp";
    public const string Ollama = "Ollama";
}

/// <summary>
/// Explicit per-operation provider routing (configuration section <c>Inference:Routing</c>).
/// A null value means the operation is not routed and must fail clearly if requested.
/// </summary>
public sealed class InferenceRoutingOptions
{
    public const string SectionName = "Inference:Routing";

    public string? Conversation { get; set; } = InferenceProviderNames.KoboldCpp;

    public string? MemoryExtraction { get; set; } = InferenceProviderNames.KoboldCpp;

    /// <summary>Unrouted until the embedding provider decision is made (P0 open decision, needed by P5).</summary>
    public string? Embedding { get; set; }

    public string? AvatarImage { get; set; } = InferenceProviderNames.KoboldCpp;

    public string? SceneImage { get; set; } = InferenceProviderNames.KoboldCpp;

    public string? GetProvider(InferenceOperation operation) => operation switch
    {
        InferenceOperation.Conversation => Conversation,
        InferenceOperation.MemoryExtraction => MemoryExtraction,
        InferenceOperation.Embedding => Embedding,
        InferenceOperation.AvatarImage => AvatarImage,
        InferenceOperation.SceneImage => SceneImage,
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown inference operation."),
    };
}
