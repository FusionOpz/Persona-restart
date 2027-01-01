using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Persona.Application.Inference;
using Persona.Infrastructure.Inference.Ollama;

namespace Persona.Tests.Inference;

public sealed class OllamaHealthCheckTests
{
    [Fact]
    public async Task Default_configuration_is_disabled_and_makes_no_network_calls()
    {
        var handler = StubHttpMessageHandler.Routes([]);
        var check = CreateCheck(handler, new OllamaOptions(), new InferenceRoutingOptions());

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Disabled, report.Status);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Enabled_provider_with_models_is_available()
    {
        var handler = StubHttpMessageHandler.Routes(new()
        {
            ["/api/version"] = (HttpStatusCode.OK, """{"version":"0.40.26"}"""),
            ["/api/tags"] = (HttpStatusCode.OK, """{"models":[{"name":"example-embed:latest"},{"name":"example-chat:8b"}]}"""),
        });
        var check = CreateCheck(handler, new OllamaOptions { Enabled = true }, new InferenceRoutingOptions { Embedding = InferenceProviderNames.Ollama });

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Available, report.Status);
        Assert.Equal("0.40.26", report.Version);
        Assert.Contains("2 models", report.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Routed_provider_without_models_is_degraded()
    {
        var handler = StubHttpMessageHandler.Routes(new()
        {
            ["/api/version"] = (HttpStatusCode.OK, """{"version":"0.40.26"}"""),
            ["/api/tags"] = (HttpStatusCode.OK, """{"models":[]}"""),
        });
        var check = CreateCheck(handler, new OllamaOptions { Enabled = true }, new InferenceRoutingOptions { Embedding = InferenceProviderNames.Ollama });

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Degraded, report.Status);
        Assert.Equal(InferenceErrorCategory.InvalidModel, report.ErrorCategory);
    }

    private static OllamaHealthCheck CreateCheck(StubHttpMessageHandler handler, OllamaOptions options, InferenceRoutingOptions routing) => new(
        handler.CreateClient(),
        Options.Create(options),
        Options.Create(routing),
        TimeProvider.System,
        NullLogger<OllamaHealthCheck>.Instance);
}
