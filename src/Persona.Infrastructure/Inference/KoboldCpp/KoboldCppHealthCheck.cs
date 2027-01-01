using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Persona.Application.Inference;

namespace Persona.Infrastructure.Inference.KoboldCpp;

/// <summary>
/// Read-only KoboldCpp diagnostics using <c>GET /api/extra/version</c> (feature flags) and
/// <c>GET /v1/models</c> (loaded text model). Never calls generation endpoints.
/// </summary>
internal sealed class KoboldCppHealthCheck(
    HttpClient httpClient,
    IOptions<KoboldCppOptions> options,
    IOptions<InferenceRoutingOptions> routing,
    TimeProvider timeProvider,
    ILogger<KoboldCppHealthCheck> logger) : IProviderHealthCheck
{
    private const string Name = InferenceProviderNames.KoboldCpp;

    public string ProviderName => Name;

    public Task<ProviderHealthReport> CheckAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return Task.FromResult(new ProviderHealthReport(
                Name, ProviderStatus.Disabled, ProviderCapabilities.None, timeProvider.GetUtcNow(), Detail: "Disabled in configuration."));
        }

        return ProviderProbe.RunAsync(Name, settings.ProbeTimeout, timeProvider, logger, ProbeAsync, cancellationToken);
    }

    private async Task<ProviderHealthReport> ProbeAsync(CancellationToken cancellationToken)
    {
        var version = await ProviderProbe.GetJsonAsync<VersionResponse>(httpClient, Name, "api/extra/version", cancellationToken);
        if (!string.Equals(version.Result, "KoboldCpp", StringComparison.OrdinalIgnoreCase))
        {
            throw new InferenceException(
                InferenceErrorCategory.MalformedResponse,
                Name,
                "The configured endpoint did not identify itself as KoboldCpp.");
        }

        var capabilities = ProviderCapabilities.None;
        if (version.Llm == true)
        {
            capabilities |= ProviderCapabilities.TextGeneration;
        }

        if (version.Txt2Img == true)
        {
            capabilities |= ProviderCapabilities.ImageGeneration;
        }

        if (version.Embeddings == true)
        {
            capabilities |= ProviderCapabilities.Embeddings;
        }

        if (version.Vision == true)
        {
            capabilities |= ProviderCapabilities.Vision;
        }

        string? textModel = null;
        if (capabilities.HasFlag(ProviderCapabilities.TextGeneration))
        {
            var models = await ProviderProbe.GetJsonAsync<ModelsResponse>(httpClient, Name, "v1/models", cancellationToken);
            textModel = models.Data is [var first, ..] ? ProviderProbe.Clip(first.Id) : null;
        }

        var required = ProviderProbe.RequiredCapabilities(routing.Value, Name);
        var missing = required & ~capabilities;
        var status = missing == ProviderCapabilities.None ? ProviderStatus.Available : ProviderStatus.Degraded;
        var detail = missing == ProviderCapabilities.None
            ? "Reachable; capabilities reported by KoboldCpp."
            : $"Reachable, but capabilities routed to KoboldCpp are not loaded: {missing}.";

        return new ProviderHealthReport(
            Name,
            status,
            capabilities,
            timeProvider.GetUtcNow(),
            Version: ProviderProbe.Clip(version.Version),
            TextModel: textModel,
            ErrorCategory: missing == ProviderCapabilities.None ? null : InferenceErrorCategory.CapabilityNotSupported,
            Detail: detail);
    }

    internal sealed class VersionResponse
    {
        [JsonPropertyName("result")]
        public string? Result { get; init; }

        [JsonPropertyName("version")]
        public string? Version { get; init; }

        [JsonPropertyName("llm")]
        public bool? Llm { get; init; }

        [JsonPropertyName("txt2img")]
        public bool? Txt2Img { get; init; }

        [JsonPropertyName("embeddings")]
        public bool? Embeddings { get; init; }

        [JsonPropertyName("vision")]
        public bool? Vision { get; init; }
    }

    internal sealed class ModelsResponse
    {
        [JsonPropertyName("data")]
        public IReadOnlyList<ModelEntry>? Data { get; init; }
    }

    internal sealed class ModelEntry
    {
        [JsonPropertyName("id")]
        public string? Id { get; init; }
    }
}
