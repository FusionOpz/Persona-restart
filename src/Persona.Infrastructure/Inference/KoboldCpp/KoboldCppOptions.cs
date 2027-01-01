namespace Persona.Infrastructure.Inference.KoboldCpp;

/// <summary>
/// Windows-hosted KoboldCpp endpoint (configuration section <c>Inference:KoboldCpp</c>). Primary provider for
/// text and images. KoboldCpp is externally managed; Persona never starts or exposes it.
/// </summary>
public sealed class KoboldCppOptions : IProviderEndpointOptions
{
    public const string SectionName = "Inference:KoboldCpp";

    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Must be a loopback or private-network address. KoboldCpp's <c>--password</c> does not protect its image
    /// endpoints, so it must never be reachable from untrusted networks. Inside a container, 127.0.0.1 is the
    /// container itself, not the Windows host.
    /// </summary>
    public Uri? BaseUrl { get; set; } = new("http://127.0.0.1:5001/");

    /// <summary>Optional KoboldCpp <c>--password</c> value. Supply through user secrets or environment variables only.</summary>
    public string? ApiKey { get; set; }

    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
