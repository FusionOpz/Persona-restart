using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Persona.Application.Inference;
using Persona.Infrastructure.Health;
using Persona.Infrastructure.Inference;
using Persona.Infrastructure.Inference.KoboldCpp;
using Persona.Infrastructure.Inference.Ollama;
using Persona.Infrastructure.Persistence;

namespace Persona.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Health-check tag for dependencies required before serving traffic.</summary>
    public const string ReadinessTag = "ready";

    public static IServiceCollection AddPersonaInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton(TimeProvider.System);

        services.AddDbContext<PersonaDbContext>(builder =>
            PersonaDbContextOptions.Configure(builder, configuration.GetConnectionString(PersonaDbContext.ConnectionStringName)));

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>(DatabaseHealthCheck.Name, tags: [ReadinessTag], timeout: TimeSpan.FromSeconds(10));

        AddInference(services, configuration);
        return services;
    }

    private static void AddInference(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<KoboldCppOptions>().Bind(configuration.GetSection(KoboldCppOptions.SectionName)).ValidateOnStart();
        services.AddOptions<OllamaOptions>().Bind(configuration.GetSection(OllamaOptions.SectionName)).ValidateOnStart();
        services.AddOptions<InferenceRoutingOptions>().Bind(configuration.GetSection(InferenceRoutingOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<KoboldCppOptions>, KoboldCppOptionsValidator>();
        services.AddSingleton<IValidateOptions<OllamaOptions>, OllamaOptionsValidator>();
        services.AddSingleton<IValidateOptions<InferenceRoutingOptions>, InferenceRoutingOptionsValidator>();

        services.AddHttpClient<KoboldCppHealthCheck>((provider, client) =>
            {
                var options = provider.GetRequiredService<IOptions<KoboldCppOptions>>().Value;
                ConfigureClient(client, options);
                if (!string.IsNullOrEmpty(options.ApiKey))
                {
                    client.DefaultRequestHeaders.Authorization = new("Bearer", options.ApiKey);
                }
            })
            .ConfigurePrimaryHttpMessageHandler(CreateHandler);

        services.AddHttpClient<OllamaHealthCheck>((provider, client) =>
                ConfigureClient(client, provider.GetRequiredService<IOptions<OllamaOptions>>().Value))
            .ConfigurePrimaryHttpMessageHandler(CreateHandler);

        services.AddTransient<IProviderHealthCheck>(provider => provider.GetRequiredService<KoboldCppHealthCheck>());
        services.AddTransient<IProviderHealthCheck>(provider => provider.GetRequiredService<OllamaHealthCheck>());
    }

    private static void ConfigureClient(HttpClient client, IProviderEndpointOptions options)
    {
        if (options.BaseUrl is { IsAbsoluteUri: true } baseUrl)
        {
            client.BaseAddress = ProviderProbe.WithTrailingSlash(baseUrl);
        }

        // Probes enforce their own timeout; this is a backstop.
        client.Timeout = options.ProbeTimeout + TimeSpan.FromSeconds(5);
        client.MaxResponseContentBufferSize = ProviderProbe.MaxResponseBytes;
    }

    // Provider endpoints are local/private. Never follow redirects (SSRF) or route them through a system proxy.
    private static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
    };
}
