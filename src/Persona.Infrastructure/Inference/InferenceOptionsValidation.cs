using Microsoft.Extensions.Options;
using Persona.Application.Inference;
using Persona.Infrastructure.Inference.KoboldCpp;
using Persona.Infrastructure.Inference.Ollama;

namespace Persona.Infrastructure.Inference;

public interface IProviderEndpointOptions
{
    bool Enabled { get; }

    Uri? BaseUrl { get; }

    TimeSpan ProbeTimeout { get; }
}

/// <summary>
/// Startup validation for provider endpoints. Endpoints come only from trusted configuration; user input must
/// never select an inference URL (SSRF protection, NFR-01).
/// </summary>
internal static class ProviderEndpointValidation
{
    private static readonly TimeSpan MinProbeTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxProbeTimeout = TimeSpan.FromMinutes(2);

    public static IEnumerable<string> Validate(string providerName, IProviderEndpointOptions options)
    {
        if (!options.Enabled)
        {
            yield break;
        }

        var url = options.BaseUrl;
        if (url is null || !url.IsAbsoluteUri)
        {
            yield return $"{providerName}: BaseUrl must be an absolute http or https URL.";
            yield break;
        }

        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
        {
            yield return $"{providerName}: BaseUrl must use http or https.";
        }

        if (!string.IsNullOrEmpty(url.UserInfo))
        {
            yield return $"{providerName}: BaseUrl must not embed credentials; use the ApiKey setting through user secrets.";
        }

        if (!string.IsNullOrEmpty(url.Query) || !string.IsNullOrEmpty(url.Fragment))
        {
            yield return $"{providerName}: BaseUrl must not contain a query string or fragment.";
        }

        if (options.ProbeTimeout < MinProbeTimeout || options.ProbeTimeout > MaxProbeTimeout)
        {
            yield return $"{providerName}: ProbeTimeout must be between {MinProbeTimeout} and {MaxProbeTimeout}.";
        }
    }
}

internal sealed class KoboldCppOptionsValidator : IValidateOptions<KoboldCppOptions>
{
    public ValidateOptionsResult Validate(string? name, KoboldCppOptions options)
    {
        var failures = ProviderEndpointValidation.Validate(InferenceProviderNames.KoboldCpp, options).ToList();
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

internal sealed class OllamaOptionsValidator : IValidateOptions<OllamaOptions>
{
    public ValidateOptionsResult Validate(string? name, OllamaOptions options)
    {
        var failures = ProviderEndpointValidation.Validate(InferenceProviderNames.Ollama, options).ToList();
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

/// <summary>
/// Every routed operation must name a known, enabled provider that Persona can use for that operation.
/// </summary>
internal sealed class InferenceRoutingOptionsValidator(
    IOptions<KoboldCppOptions> koboldCpp,
    IOptions<OllamaOptions> ollama) : IValidateOptions<InferenceRoutingOptions>
{
    private static readonly InferenceOperation[] ImageOperations = [InferenceOperation.AvatarImage, InferenceOperation.SceneImage];

    public ValidateOptionsResult Validate(string? name, InferenceRoutingOptions options)
    {
        var failures = new List<string>();

        foreach (var operation in Enum.GetValues<InferenceOperation>())
        {
            var provider = options.GetProvider(operation);
            if (provider is null)
            {
                continue;
            }

            switch (provider)
            {
                case InferenceProviderNames.KoboldCpp when !koboldCpp.Value.Enabled:
                case InferenceProviderNames.Ollama when !ollama.Value.Enabled:
                    failures.Add($"Routing.{operation} targets '{provider}', which is disabled. Enable it or route the operation elsewhere.");
                    break;
                case InferenceProviderNames.Ollama when ImageOperations.Contains(operation):
                    failures.Add($"Routing.{operation} cannot target Ollama; image generation is provided by KoboldCpp.");
                    break;
                case InferenceProviderNames.KoboldCpp or InferenceProviderNames.Ollama:
                    break;
                default:
                    failures.Add($"Routing.{operation} targets unknown provider '{provider}'. Valid values: {InferenceProviderNames.KoboldCpp}, {InferenceProviderNames.Ollama}.");
                    break;
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
