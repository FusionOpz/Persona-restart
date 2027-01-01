using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Persona.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts Persona.Web in-process with deterministic configuration: no database unless supplied, KoboldCpp
/// pointed at a closed local port (so it is reported unavailable) and Ollama disabled.
/// </summary>
public sealed class PersonaWebApplicationFactory(IReadOnlyDictionary<string, string?>? overrides = null)
    : WebApplicationFactory<Program>
{
    /// <summary>Port 9 (discard) is not expected to have a listener on developer machines or CI runners.</summary>
    public const string UnreachableKoboldUrl = "http://127.0.0.1:9/";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Persona"] = string.Empty,
                ["Inference:KoboldCpp:BaseUrl"] = UnreachableKoboldUrl,
                ["Inference:KoboldCpp:ApiKey"] = null,
                ["Inference:Ollama:Enabled"] = "false",
            };

            foreach (var (key, value) in overrides ?? new Dictionary<string, string?>())
            {
                settings[key] = value;
            }

            configuration.AddInMemoryCollection(settings);
        });
    }
}
