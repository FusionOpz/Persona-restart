namespace Persona.Application.Inference;

/// <summary>
/// Reference image for image-to-image conditioning (avatar variations, scene continuity).
/// </summary>
/// <param name="Strength">Denoising strength in [0, 1]; lower values stay closer to the reference.</param>
public sealed record ImageReference(ReadOnlyMemory<byte> Content, string ContentType, double Strength);

/// <param name="Reference">When set, the provider performs image-to-image; otherwise text-to-image.</param>
public sealed record ImageGenerationRequest(
    string Prompt,
    int Width,
    int Height,
    string CorrelationId,
    string? NegativePrompt = null,
    int? Steps = null,
    long? Seed = null,
    int ImageCount = 1,
    ImageReference? Reference = null);

/// <param name="Seed">Seed actually used, when the provider reports it (visual provenance).</param>
public sealed record GeneratedImage(ReadOnlyMemory<byte> Content, string ContentType, int Width, int Height, long? Seed);

public sealed record ImageGenerationResult(
    IReadOnlyList<GeneratedImage> Images,
    string ProviderName,
    string? Model);

/// <summary>
/// Image generation contract (FR-10.3). Called only from durable job workers, never directly from UI
/// (FR-04.7). Implementations validate output content type and size before returning.
/// </summary>
public interface IImageGenerationProvider
{
    string ProviderName { get; }

    Task<ImageGenerationResult> GenerateAsync(ImageGenerationRequest request, CancellationToken cancellationToken);
}
