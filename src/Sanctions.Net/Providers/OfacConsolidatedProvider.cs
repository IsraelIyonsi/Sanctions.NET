using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>Provider for the OFAC Consolidated (non-SDN) list.</summary>
public sealed class OfacConsolidatedProvider : HttpSanctionsListProvider
{
    /// <summary>Creates the provider, optionally pointing at a mirror of the consolidated CSV.</summary>
    public OfacConsolidatedProvider(HttpClient httpClient, string url = SanctionsListUrls.OfacConsolidated)
        : base(httpClient, ListSource.OfacConsolidated, url, new OfacCsvParser())
    {
    }
}
