using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persona.Application.Inference;
using Persona.Infrastructure;

namespace Persona.IntegrationTests;

/// <summary>
/// Opt-in checks against real, externally managed providers. Skipped unless the corresponding environment
/// variable is set, so normal and CI runs never depend on KoboldCpp, Ollama or a GPU.
/// <list type="bullet">
/// <item><c>PERSONA_LIVE_KOBOLDCPP_URL</c>, e.g. http://127.0.0.1:5001/</item>
/// <item><c>PERSONA_LIVE_OLLAMA_URL</c>, e.g. http://127.0.0.1:11434/</item>
/// </list>
/// </summary>
public sealed class LiveProviderSmokeTests(ITestOutputHelper output)
{
    [Fact]
    public async Task KoboldCpp_is_reachable_and_reports_text_generation()
    {
        var url = Environment.GetEnvironmentVariable("PERSONA_LIVE_KOBOLDCPP_URL");
        Assert.SkipWhen(string.IsNullOrWhiteSpace(url), "Set PERSONA_LIVE_KOBOLDCPP_URL to run the live KoboldCpp smoke test.");

        var report = await ProbeAsync(InferenceProviderNames.KoboldCpp, new()
        {
            ["Inference:KoboldCpp:BaseUrl"] = url,
            ["Inference:KoboldCpp:ApiKey"] = Environment.GetEnvironmentVariable("PERSONA_LIVE_KOBOLDCPP_API_KEY"),
        });

        Assert.NotEqual(ProviderStatus.Unavailable, report.Status);
        Assert.True(report.Capabilities.HasFlag(ProviderCapabilities.TextGeneration), "KoboldCpp has no text model loaded.");
    }

    [Fact]
    public async Task Ollama_is_reachable_when_explicitly_enabled()
    {
        var url = Environment.GetEnvironmentVariable("PERSONA_LIVE_OLLAMA_URL");
        Assert.SkipWhen(string.IsNullOrWhiteSpace(url), "Set PERSONA_LIVE_OLLAMA_URL to run the live Ollama smoke test.");

        var report = await ProbeAsync(InferenceProviderNames.Ollama, new()
        {
            ["Inference:Ollama:Enabled"] = "true",
            ["Inference:Ollama:BaseUrl"] = url,
        });

        Assert.Equal(ProviderStatus.Available, report.Status);
        Assert.False(string.IsNullOrWhiteSpace(report.Version));
    }

    private async Task<ProviderHealthReport> ProbeAsync(string providerName, Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddPersonaInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var check = provider.GetServices<IProviderHealthCheck>().Single(candidate => candidate.ProviderName == providerName);
        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        output.WriteLine(
            $"{report.ProviderName}: {report.Status}; version={report.Version ?? "n/a"}; capabilities={report.Capabilities}; " +
            $"textModel={report.TextModel ?? "n/a"}; error={report.ErrorCategory?.ToString() ?? "none"}; detail={report.Detail}");
        return report;
    }
}
