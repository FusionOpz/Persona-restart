using System.Net;
using System.Text;

namespace Persona.Tests.Inference;

/// <summary>Deterministic stand-in for a provider HTTP endpoint; records every request path.</summary>
internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    : HttpMessageHandler
{
    public List<(HttpMethod Method, string Path)> Requests { get; } = [];

    public static StubHttpMessageHandler Routes(Dictionary<string, (HttpStatusCode Status, string Body)> routes) =>
        new((request, _) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            var response = routes.TryGetValue(path, out var route)
                ? new HttpResponseMessage(route.Status) { Content = new StringContent(route.Body, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
            return Task.FromResult(response);
        });

    public HttpClient CreateClient() => new(this) { BaseAddress = new Uri("http://provider.test/") };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.Method, request.RequestUri!.AbsolutePath));
        return respond(request, cancellationToken);
    }
}
