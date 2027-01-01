namespace Persona.Application.Inference;

public sealed record EmbeddingRequest(IReadOnlyList<string> Inputs, string CorrelationId, string? Model = null);

/// <param name="Model">Embedding model identifier; stored with vectors so indexes can be rebuilt on model change.</param>
public sealed record EmbeddingResult(
    IReadOnlyList<ReadOnlyMemory<float>> Vectors,
    int Dimensions,
    string ProviderName,
    string Model);

/// <summary>
/// Embedding contract for scoped memory retrieval (P5). The embedding provider is an open P0 decision
/// (KoboldCpp vs optional Ollama) and is unrouted by default.
/// </summary>
public interface IEmbeddingProvider
{
    string ProviderName { get; }

    Task<EmbeddingResult> EmbedAsync(EmbeddingRequest request, CancellationToken cancellationToken);
}
