namespace Persona.Infrastructure.Inference.Ollama;

/// <summary>
/// Optional WSL2-hosted Ollama endpoint (configuration section <c>Inference:Ollama</c>). Disabled by default;
/// Persona must start and operate without it (FR-10.4, AT-14).
/// </summary>
public sealed class OllamaOptions : IProviderEndpointOptions
{
    public const string SectionName = "Inference:Ollama";

    public bool Enabled { get; set; }

    /// <summary>Windows-to-WSL2 localhost forwarding must be verified; do not hard-code transient WSL IPs.</summary>
    public Uri? BaseUrl { get; set; } = new("http://127.0.0.1:11434/");

    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
