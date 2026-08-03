using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>
/// Provider for the EU Consolidated Financial Sanctions List. The URL is pluggable so
/// organisations with their own DG FISMA token can supply it.
/// </summary>
public sealed class EuConsolidatedProvider : HttpSanctionsListProvider
{
    /// <summary>Creates the provider, optionally with a tokenised feed URL.</summary>
    public EuConsolidatedProvider(HttpClient httpClient, string url = SanctionsListUrls.EuConsolidated)
        : base(httpClient, ListSource.EuConsolidated, url, new EuXmlParser())
    {
    }
}
