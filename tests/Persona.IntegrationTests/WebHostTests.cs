using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Persona.IntegrationTests.Infrastructure;

namespace Persona.IntegrationTests;

public sealed class WebHostTests
{
    [Fact]
    public async Task Liveness_is_healthy_without_database_or_inference_providers()
    {
        await using var factory = new PersonaWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(0, json.RootElement.GetProperty("checks").GetArrayLength());
    }

    [Fact]
    public async Task Readiness_reports_a_missing_connection_string_actionably()
    {
        await using var factory = new PersonaWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        var check = Assert.Single(json.RootElement.GetProperty("checks").EnumerateArray());
        Assert.Equal("database", check.GetProperty("name").GetString());
        Assert.Contains("ConnectionStrings:Persona", check.GetProperty("description").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Readiness_reports_an_unreachable_database_without_leaking_connection_details()
    {
        await using var factory = new PersonaWebApplicationFactory(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Persona"] = "Host=127.0.0.1;Port=9;Database=persona;Username=persona;Password=not-a-secret;Timeout=3",
        });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("not-a-secret", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Port=9", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Status_page_states_no_AI_features_and_shows_provider_diagnostics()
    {
        await using var factory = new PersonaWebApplicationFactory();
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains("No AI features are available yet.", html, StringComparison.Ordinal);
        Assert.Contains("KoboldCpp", html, StringComparison.Ordinal);
        Assert.Contains("ProviderUnavailable", html, StringComparison.Ordinal);
        Assert.Contains("Optional provider; disabled in configuration.", html, StringComparison.Ordinal);
        Assert.DoesNotContain(PersonaWebApplicationFactory.UnreachableKoboldUrl, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_routes_return_not_found()
    {
        await using var factory = new PersonaWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/does-not-exist", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_inference_routing_prevents_startup()
    {
        await using var factory = new PersonaWebApplicationFactory(new Dictionary<string, string?>
        {
            ["Inference:Routing:Conversation"] = "Ollama",
        });

        var error = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        Assert.Contains(error.Failures, failure => failure.Contains("disabled", StringComparison.Ordinal));
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
}
