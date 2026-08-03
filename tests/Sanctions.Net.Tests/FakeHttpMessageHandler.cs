using System.Net;

namespace Sanctions.Net.Tests;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> _responses = [];

    public List<string> RequestedUrls { get; } = [];

    public FakeHttpMessageHandler Map(string url, byte[] body)
    {
        _responses[url] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };

        return this;
    }

    public FakeHttpMessageHandler MapFailure(string url, HttpStatusCode statusCode)
    {
        _responses[url] = () => new HttpResponseMessage(statusCode);

        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        RequestedUrls.Add(url);

        return Task.FromResult(_responses.TryGetValue(url, out var factory)
            ? factory()
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
