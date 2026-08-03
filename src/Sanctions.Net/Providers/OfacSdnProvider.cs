using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>Provider for the OFAC Specially Designated Nationals list.</summary>
public sealed class OfacSdnProvider : HttpSanctionsListProvider
{
    /// <summary>Creates the provider, optionally pointing at a mirror of the SDN CSV.</summary>
    public OfacSdnProvider(HttpClient httpClient, string url = SanctionsListUrls.OfacSdn)
        : base(httpClient, ListSource.OfacSdn, url, new OfacCsvParser())
    {
    }
}
