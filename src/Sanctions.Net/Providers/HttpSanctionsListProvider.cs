using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>Shared HTTP download-and-parse behaviour for list providers.</summary>
public abstract class HttpSanctionsListProvider : ISanctionsListProvider
{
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
    public async Task<SanctionsList> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

            return _parser.Parse(stream, Source);
        }
        catch (HttpRequestException exception)
        {
            throw new SanctionsListDownloadException(Source, Url, exception);
        }
    }
}
