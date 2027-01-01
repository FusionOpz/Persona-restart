namespace Persona.Application.Inference;

/// <summary>
/// Failure categories that callers and the UI must be able to distinguish so errors stay actionable.
/// </summary>
public enum InferenceErrorCategory
{
    /// <summary>The provider could not be reached (process not running, connection refused, DNS failure).</summary>
    ProviderUnavailable,

    /// <summary>The provider did not answer within the configured timeout.</summary>
    Timeout,

    /// <summary>The provider rejected the credentials or the request was not authorized.</summary>
    Unauthorized,

    /// <summary>The requested or configured model is not loaded or not valid for the operation.</summary>
    InvalidModel,

    /// <summary>The provider does not support the requested capability (for example, no image model loaded).</summary>
    CapabilityNotSupported,

    /// <summary>The provider or Persona rejected the request because of queue length or concurrency limits.</summary>
    QueueRejected,

    /// <summary>The provider answered with content that failed validation (shape, size or type).</summary>
    MalformedResponse,

    /// <summary>The caller cancelled the operation.</summary>
    Cancelled,

    /// <summary>The provider reported an error that does not fit another category.</summary>
    ProviderError,
}

/// <summary>
/// Raised by provider adapters for every expected inference failure. Adapters must not leak provider-specific
/// exception types across the application boundary.
/// </summary>
public sealed class InferenceException : Exception
{
    public InferenceException()
        : this(InferenceErrorCategory.ProviderError, "unknown", "Inference failed.")
    {
    }

    public InferenceException(string message)
        : this(InferenceErrorCategory.ProviderError, "unknown", message)
    {
    }

    public InferenceException(string message, Exception innerException)
        : this(InferenceErrorCategory.ProviderError, "unknown", message, innerException)
    {
    }

    public InferenceException(
        InferenceErrorCategory category,
        string providerName,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Category = category;
        ProviderName = providerName;
    }

    public InferenceErrorCategory Category { get; }

    public string ProviderName { get; }
}
