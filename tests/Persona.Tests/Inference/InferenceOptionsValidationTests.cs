using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Persona.Application.Inference;
using Persona.Infrastructure;
using Persona.Infrastructure.Inference.KoboldCpp;
using Persona.Infrastructure.Inference.Ollama;

namespace Persona.Tests.Inference;

public sealed class InferenceOptionsValidationTests
{
    [Fact]
    public void Defaults_are_valid_and_do_not_require_Ollama()
    {
        using var services = BuildServices([]);

        var kobold = services.GetRequiredService<IOptions<KoboldCppOptions>>().Value;
        var ollama = services.GetRequiredService<IOptions<OllamaOptions>>().Value;
        var routing = services.GetRequiredService<IOptions<InferenceRoutingOptions>>().Value;

        Assert.True(kobold.Enabled);
        Assert.False(ollama.Enabled);
        Assert.Equal(InferenceProviderNames.KoboldCpp, routing.Conversation);
        Assert.Equal(InferenceProviderNames.KoboldCpp, routing.SceneImage);
        Assert.Null(routing.Embedding);
    }

    [Fact]
    public void Routing_to_a_disabled_provider_fails_validation()
    {
        using var services = BuildServices(new() { ["Inference:Routing:Embedding"] = "Ollama" });

        var error = Assert.Throws<OptionsValidationException>(
            () => services.GetRequiredService<IOptions<InferenceRoutingOptions>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains("Embedding", StringComparison.Ordinal) && failure.Contains("disabled", StringComparison.Ordinal));
    }

    [Fact]
    public void Disabling_KoboldCpp_while_it_is_routed_fails_validation()
    {
        using var services = BuildServices(new() { ["Inference:KoboldCpp:Enabled"] = "false" });

        var error = Assert.Throws<OptionsValidationException>(
            () => services.GetRequiredService<IOptions<InferenceRoutingOptions>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains("Conversation", StringComparison.Ordinal));
    }

    [Fact]
    public void Image_operations_cannot_be_routed_to_Ollama()
    {
        using var services = BuildServices(new()
        {
            ["Inference:Ollama:Enabled"] = "true",
            ["Inference:Routing:Embedding"] = "Ollama",
            ["Inference:Routing:AvatarImage"] = "Ollama",
        });

        var error = Assert.Throws<OptionsValidationException>(
            () => services.GetRequiredService<IOptions<InferenceRoutingOptions>>().Value);
        var failure = Assert.Single(error.Failures);
        Assert.Contains("AvatarImage", failure, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_provider_names_fail_validation()
    {
        using var services = BuildServices(new() { ["Inference:Routing:Conversation"] = "ComfyUI" });

        var error = Assert.Throws<OptionsValidationException>(
            () => services.GetRequiredService<IOptions<InferenceRoutingOptions>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains("unknown provider 'ComfyUI'", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("ftp://127.0.0.1:5001/")]
    [InlineData("http://user:secret@127.0.0.1:5001/")]
    [InlineData("http://127.0.0.1:5001/?redirect=elsewhere")]
    public void Unsafe_base_urls_fail_validation(string baseUrl)
    {
        using var services = BuildServices(new() { ["Inference:KoboldCpp:BaseUrl"] = baseUrl });

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<KoboldCppOptions>>().Value);
    }

    [Fact]
    public void Probe_timeout_outside_bounds_fails_validation()
    {
        using var services = BuildServices(new() { ["Inference:KoboldCpp:ProbeTimeout"] = "00:10:00" });

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<KoboldCppOptions>>().Value);
    }

    private static ServiceProvider BuildServices(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPersonaInfrastructure(configuration);
        return services.BuildServiceProvider();
    }
}
