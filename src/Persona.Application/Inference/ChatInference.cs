namespace Persona.Application.Inference;

public enum ChatRole
{
    System,
    User,
    Assistant,
}

public sealed record ChatMessage(ChatRole Role, string Content);

/// <summary>Optional sampling overrides. Null values defer to the provider/model defaults.</summary>
public sealed record ChatSamplingSettings(
    int? MaxOutputTokens = null,
    double? Temperature = null,
    double? TopP = null,
    IReadOnlyList<string>? StopSequences = null);

/// <param name="Messages">Fully assembled prompt messages. Prompt assembly is an application concern, not a provider concern.</param>
/// <param name="Model">Explicit model identifier, or null to use the model currently loaded by the provider.</param>
/// <param name="CorrelationId">Correlates logs, metadata and provider calls without logging message bodies.</param>
public sealed record ChatCompletionRequest(
    IReadOnlyList<ChatMessage> Messages,
    string CorrelationId,
    string? Model = null,
    ChatSamplingSettings? Settings = null);

public sealed record InferenceUsage(int? PromptTokens, int? CompletionTokens);

/// <summary>A streamed fragment. The final update carries <see cref="FinishReason"/>.</summary>
public sealed record ChatStreamUpdate(string TextDelta, string? FinishReason = null);

/// <param name="Model">Model identifier reported by the provider; recorded as provenance.</param>
public sealed record ChatCompletionResult(
    string Content,
    string ProviderName,
    string Model,
    string? FinishReason,
    InferenceUsage? Usage = null);

/// <summary>
/// Text generation contract (FR-10.2). Implementations must honour cancellation, treat provider output as
/// untrusted, and throw <see cref="InferenceException"/> with an accurate category on failure.
/// </summary>
public interface IChatInferenceProvider
{
    string ProviderName { get; }

    Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken);

    IAsyncEnumerable<ChatStreamUpdate> StreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken);
}
