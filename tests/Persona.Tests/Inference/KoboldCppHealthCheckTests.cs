using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Persona.Application.Inference;
using Persona.Infrastructure.Inference.KoboldCpp;

namespace Persona.Tests.Inference;

public sealed class KoboldCppHealthCheckTests
{
    private const string TextAndImageVersion =
        """{"result":"KoboldCpp","version":"1.99.1","llm":true,"txt2img":true,"embeddings":false,"vision":false,"protected":false}""";

    private const string Models = """{"object":"list","data":[{"id":"koboldcpp/Example-12B-Q4_K_M","object":"model"}]}""";

    [Fact]
    public async Task Disabled_provider_reports_disabled_without_network_calls()
    {
        var handler = StubHttpMessageHandler.Routes([]);
        var check = CreateCheck(handler, new KoboldCppOptions { Enabled = false });

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Disabled, report.Status);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Reports_version_capabilities_and_text_model_using_only_read_only_requests()
    {
        var handler = StubHttpMessageHandler.Routes(new()
        {
            ["/api/extra/version"] = (HttpStatusCode.OK, TextAndImageVersion),
            ["/v1/models"] = (HttpStatusCode.OK, Models),
        });
        var check = CreateCheck(handler);

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Available, report.Status);
        Assert.Equal("1.99.1", report.Version);
        Assert.Equal("koboldcpp/Example-12B-Q4_K_M", report.TextModel);
        Assert.Equal(ProviderCapabilities.TextGeneration | ProviderCapabilities.ImageGeneration, report.Capabilities);
        Assert.Null(report.ErrorCategory);
        Assert.All(handler.Requests, request => Assert.Equal(HttpMethod.Get, request.Method));
    }

    [Fact]
    public async Task Missing_image_model_while_images_are_routed_is_degraded()
    {
        var handler = StubHttpMessageHandler.Routes(new()
        {
            ["/api/extra/version"] = (HttpStatusCode.OK, """{"result":"KoboldCpp","version":"1.99.1","llm":true,"txt2img":false}"""),
            ["/v1/models"] = (HttpStatusCode.OK, Models),
        });
        var check = CreateCheck(handler);

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Degraded, report.Status);
        Assert.Equal(InferenceErrorCategory.CapabilityNotSupported, report.ErrorCategory);
        Assert.Contains(nameof(ProviderCapabilities.ImageGeneration), report.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Connection_failure_is_unavailable_and_does_not_leak_the_endpoint()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException("No connection could be made (10.1.2.3:5001)"));
        var check = CreateCheck(handler);

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Unavailable, report.Status);
        Assert.Equal(InferenceErrorCategory.ProviderUnavailable, report.ErrorCategory);
        Assert.DoesNotContain("10.1.2.3", report.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Slow_provider_is_reported_as_timeout()
    {
        var handler = new StubHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var check = CreateCheck(handler, new KoboldCppOptions { ProbeTimeout = TimeSpan.FromMilliseconds(100) });

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Unavailable, report.Status);
        Assert.Equal(InferenceErrorCategory.Timeout, report.ErrorCategory);
    }

    [Fact]
    public async Task Caller_cancellation_propagates_instead_of_being_reported()
    {
        var handler = StubHttpMessageHandler.Routes(new() { ["/api/extra/version"] = (HttpStatusCode.OK, TextAndImageVersion) });
        var check = CreateCheck(handler);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => check.CheckAsync(cancelled.Token));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "not json", InferenceErrorCategory.MalformedResponse)]
    [InlineData(HttpStatusCode.OK, """{"result":"SomeOtherServer","version":"9"}""", InferenceErrorCategory.MalformedResponse)]
    [InlineData(HttpStatusCode.Unauthorized, "{}", InferenceErrorCategory.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError, "{}", InferenceErrorCategory.ProviderError)]
    public async Task Invalid_responses_are_categorised(HttpStatusCode status, string body, InferenceErrorCategory expected)
    {
        var handler = StubHttpMessageHandler.Routes(new() { ["/api/extra/version"] = (status, body) });
        var check = CreateCheck(handler);

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ProviderStatus.Unavailable, report.Status);
        Assert.Equal(expected, report.ErrorCategory);
    }

    [Fact]
    public async Task Oversized_responses_are_rejected()
    {
        var huge = "{\"result\":\"KoboldCpp\",\"version\":\"" + new string('x', 300 * 1024) + "\"}";
        var handler = StubHttpMessageHandler.Routes(new() { ["/api/extra/version"] = (HttpStatusCode.OK, huge) });
        var check = CreateCheck(handler);

        var report = await check.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(InferenceErrorCategory.MalformedResponse, report.ErrorCategory);
    }

    private static KoboldCppHealthCheck CreateCheck(StubHttpMessageHandler handler, KoboldCppOptions? options = null) => new(
        handler.CreateClient(),
        Options.Create(options ?? new KoboldCppOptions()),
        Options.Create(new InferenceRoutingOptions()),
        TimeProvider.System,
        NullLogger<KoboldCppHealthCheck>.Instance);
}
