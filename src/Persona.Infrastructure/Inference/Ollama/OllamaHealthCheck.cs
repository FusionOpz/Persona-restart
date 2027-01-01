using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Persona.Application.Inference;

namespace Persona.Infrastructure.Inference.Ollama;

/// <summary>
/// Read-only diagnostics for the optional WSL2 Ollama provider using <c>GET /api/version</c> and
/// <c>GET /api/tags</c>. When disabled, no network call is made.
/// </summary>
internal sealed class OllamaHealthCheck(
    HttpClient httpClient,
    IOptions<OllamaOptions> options,
    IOptions<InferenceRoutingOptions> routing,
    TimeProvider timeProvider,
    ILogger<OllamaHealthCheck> logger) : IProviderHealthCheck
{
    private const string Name = InferenceProviderNames.Ollama;

    public string ProviderName => Name;

    public Task<ProviderHealthReport> CheckAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return Task.FromResult(new ProviderHealthReport(
                Name, ProviderStatus.Disabled, ProviderCapabilities.None, timeProvider.GetUtcNow(), Detail: "Optional provider; disabled in configuration."));
        }

        return ProviderProbe.RunAsync(Name, settings.ProbeTimeout, timeProvider, logger, ProbeAsync, cancellationToken);
    }

    private async Task<ProviderHealthReport> ProbeAsync(CancellationToken cancellationToken)
    {
        var version = await ProviderProbe.GetJsonAsync<VersionResponse>(httpClient, Name, "api/version", cancellationToken);
        if (string.IsNullOrWhiteSpace(version.Version))
        {
            throw new InferenceException(
                InferenceErrorCategory.MalformedResponse,
                Name,
                "The configured endpoint did not report an Ollama version.");
        }

        var tags = await ProviderProbe.GetJsonAsync<TagsResponse>(httpClient, Name, "api/tags", cancellationToken);
        var modelCount = tags.Models?.Count ?? 0;

        // Ollama serves chat and embeddings through the same installed models; which model suits which
        // operation is verified by live smoke tests, not inferred here.
        var capabilities = modelCount > 0
            ? ProviderCapabilities.TextGeneration | ProviderCapabilities.Embeddings
            : ProviderCapabilities.None;

        var missing = ProviderProbe.RequiredCapabilities(routing.Value, Name) & ~capabilities;
        return new ProviderHealthReport(
            Name,
            missing == ProviderCapabilities.None ? ProviderStatus.Available : ProviderStatus.Degraded,
            capabilities,
            timeProvider.GetUtcNow(),
            Version: ProviderProbe.Clip(version.Version),
            ErrorCategory: missing == ProviderCapabilities.None ? null : InferenceErrorCategory.InvalidModel,
            Detail: modelCount == 1 ? "Reachable; 1 model installed." : $"Reachable; {modelCount} models installed.");
    }

    internal sealed class VersionResponse
    {
        [JsonPropertyName("version")]
        public string? Version { get; init; }
    }

    internal sealed class TagsResponse
    {
        [JsonPropertyName("models")]
        public IReadOnlyList<TagEntry>? Models { get; init; }
    }

    internal sealed class TagEntry
    {
        [JsonPropertyName("name")]
        public string? Name { get; init; }
    }
}
