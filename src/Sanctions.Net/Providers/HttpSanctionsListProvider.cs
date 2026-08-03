using System.Net.Http.Headers;
using System.Xml;
using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>Shared HTTP download-and-parse behaviour for list providers.</summary>
public abstract class HttpSanctionsListProvider : ISanctionsListProvider
{
    internal const long MaxFeedBytes = 512L * 1024 * 1024;

    private const string UserAgentProductName = "Sanctions.NET";
    private const string UserAgentFallbackVersion = "0.1.0";
    private const string UserAgentComment = "(+https://github.com/IsraelIyonsi/Sanctions.Net)";

    private static readonly ProductInfoHeaderValue UserAgentProduct = new(
        UserAgentProductName,
        typeof(HttpSanctionsListProvider).Assembly.GetName().Version?.ToString(3) ?? UserAgentFallbackVersion);

    private static readonly ProductInfoHeaderValue UserAgentSuffix = new(UserAgentComment);

    private readonly HttpClient _httpClient;
    private readonly ISanctionsListParser _parser;

    /// <summary>Wires the provider to an injected <see cref="HttpClient"/> and feed URL.</summary>
    protected HttpSanctionsListProvider(HttpClient httpClient, ListSource source, string url, ISanctionsListParser parser)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _parser = parser;
        Source = source;
        Url = url;
    }

    /// <inheritdoc />
    public ListSource Source { get; }

    /// <summary>The feed URL this provider downloads from.</summary>
    public string Url { get; }

    /// <inheritdoc />
    public virtual async Task<SanctionsList> LoadAsync(CancellationToken cancellationToken = default)
    {
        using var feed = await DownloadAsync(Url, cancellationToken).ConfigureAwait(false);
        var list = ParseFeed(feed);
        EnsureNotEmpty(list);

        return list;
    }

    /// <summary>Downloads <paramref name="url"/> into memory, enforcing the feed size limit and wrapping transport failures.</summary>
    protected async Task<MemoryStream> DownloadAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
            {
                request.Headers.UserAgent.Add(UserAgentProduct);
                request.Headers.UserAgent.Add(UserAgentSuffix);
            }

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var declaredLength = response.Content.Headers.ContentLength;

            if (declaredLength > MaxFeedBytes)
            {
                throw new SanctionsListDownloadException(Source, url, $"The feed declared {declaredLength} bytes, above the {MaxFeedBytes} byte limit.");
            }

            var buffer = new MemoryStream();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using var limited = new LengthLimitedStream(stream, MaxFeedBytes);
            await limited.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            buffer.Position = 0;

            return buffer;
        }
        catch (HttpRequestException exception)
        {
            throw new SanctionsListDownloadException(Source, url, exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SanctionsListDownloadException(Source, url, exception);
        }
        catch (IOException exception)
        {
            throw new SanctionsListDownloadException(Source, url, exception);
        }
    }

    /// <summary>Parses the downloaded feed, wrapping document-level format failures.</summary>
    protected SanctionsList ParseFeed(Stream feed)
    {
        try
        {
            return _parser.Parse(feed, Source);
        }
        catch (XmlException exception)
        {
            throw new SanctionsListDownloadException(Source, Url, exception);
        }
    }

    /// <summary>Fails loudly when a feed parses to zero entities instead of screening nothing.</summary>
    protected void EnsureNotEmpty(SanctionsList list)
    {
        if (list.Entities.Count == 0)
        {
            throw new EmptySanctionsListException(Source, Url);
        }
    }
}
