using System.Net;

namespace Sanctions.Net.Tests;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> _responses = [];

    public List<string> RequestedUrls { get; } = [];

    public List<string> RequestedUserAgents { get; } = [];

    public FakeHttpMessageHandler Map(string url, byte[] body)
    {
        _responses[url] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };

        return this;
    }

    public FakeHttpMessageHandler Map(string url, HttpContent content)
    {
        _responses[url] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = content };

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
        RequestedUserAgents.Add(request.Headers.UserAgent.ToString());

        return Task.FromResult(_responses.TryGetValue(url, out var factory)
            ? factory()
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}

public sealed class ThrowingHttpMessageHandler(Exception exception) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromException<HttpResponseMessage>(exception);
}
