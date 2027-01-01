using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Persona.Application.Inference;

namespace Persona.Infrastructure.Inference;

/// <summary>
/// Shared plumbing for read-only provider diagnostics: bounded JSON reads and consistent error categorisation.
/// Provider responses are untrusted input.
/// </summary>
internal static class ProviderProbe
{
    /// <summary>Diagnostic responses are tiny; anything larger is treated as malformed.</summary>
    public const int MaxResponseBytes = 256 * 1024;

    /// <summary>Upper bound for strings copied from provider responses into reports shown in the UI.</summary>
    public const int MaxReportedStringLength = 200;

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static async Task<T> GetJsonAsync<T>(
        HttpClient client,
        string providerName,
        string relativePath,
        CancellationToken cancellationToken)
        where T : class
    {
        using var response = await client.GetAsync(
            new Uri(relativePath, UriKind.Relative),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InferenceException(
                InferenceErrorCategory.Unauthorized,
                providerName,
                $"{providerName} rejected the request (HTTP {(int)response.StatusCode}). Check the configured API key.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new InferenceException(
                InferenceErrorCategory.ProviderError,
                providerName,
                $"{providerName} returned HTTP {(int)response.StatusCode} for {relativePath}.");
        }

        if (response.Content.Headers.ContentLength > MaxResponseBytes)
        {
            throw Malformed(providerName, relativePath, "response exceeded the size limit");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxResponseBytes)
            {
                throw Malformed(providerName, relativePath, "response exceeded the size limit");
            }

            buffer.Write(chunk, 0, read);
        }

        try
        {
            return JsonSerializer.Deserialize<T>(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), SerializerOptions)
                ?? throw Malformed(providerName, relativePath, "response was empty");
        }
        catch (JsonException ex)
        {
            throw Malformed(providerName, relativePath, "response was not valid JSON of the expected shape", ex);
        }
    }

    /// <summary>
    /// Runs a probe with the configured timeout and converts every expected failure into a report.
    /// Caller cancellation is propagated, not reported.
    /// </summary>
    public static async Task<ProviderHealthReport> RunAsync(
        string providerName,
        TimeSpan timeout,
        TimeProvider timeProvider,
        ILogger logger,
        Func<CancellationToken, Task<ProviderHealthReport>> probe,
        CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        try
        {
            return await probe(timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failure(InferenceErrorCategory.Timeout, $"No response within {timeout.TotalSeconds:0.#} s.");
        }
        catch (HttpRequestException ex)
        {
            // Full exception (including the endpoint) goes to server logs only, never to the UI report.
            logger.LogWarning(ex, "{Provider} diagnostic probe could not connect.", providerName);
            return Failure(InferenceErrorCategory.ProviderUnavailable, "Could not connect. Is the provider running and reachable from Persona?");
        }
        catch (InferenceException ex)
        {
            logger.LogWarning(ex, "{Provider} diagnostic probe failed ({Category}).", providerName, ex.Category);
            return Failure(ex.Category, ex.Message);
        }

        ProviderHealthReport Failure(InferenceErrorCategory category, string detail) => new(
            providerName,
            ProviderStatus.Unavailable,
            ProviderCapabilities.None,
            timeProvider.GetUtcNow(),
            ErrorCategory: category,
            Detail: detail);
    }

    public static ProviderCapabilities RequiredCapabilities(InferenceRoutingOptions routing, string providerName)
    {
        var required = ProviderCapabilities.None;
        foreach (var operation in Enum.GetValues<InferenceOperation>())
        {
            if (!string.Equals(routing.GetProvider(operation), providerName, StringComparison.Ordinal))
            {
                continue;
            }

            required |= operation switch
            {
                InferenceOperation.Conversation or InferenceOperation.MemoryExtraction => ProviderCapabilities.TextGeneration,
                InferenceOperation.Embedding => ProviderCapabilities.Embeddings,
                InferenceOperation.AvatarImage or InferenceOperation.SceneImage => ProviderCapabilities.ImageGeneration,
                _ => ProviderCapabilities.None,
            };
        }

        return required;
    }

    public static string? Clip(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= MaxReportedStringLength ? trimmed : trimmed[..MaxReportedStringLength] + "…";
    }

    public static Uri WithTrailingSlash(Uri baseUrl) =>
        baseUrl.AbsoluteUri.EndsWith('/') ? baseUrl : new Uri(baseUrl.AbsoluteUri + "/");

    private static InferenceException Malformed(string providerName, string path, string reason, Exception? inner = null) =>
        new(InferenceErrorCategory.MalformedResponse, providerName, $"{providerName} {path}: {reason}.", inner);
}
