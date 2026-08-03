using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>Provider for the UN Security Council Consolidated List.</summary>
public sealed class UnConsolidatedProvider : HttpSanctionsListProvider
{
    /// <summary>Creates the provider, optionally pointing at a mirror of the UN XML feed.</summary>
    public UnConsolidatedProvider(HttpClient httpClient, string url = SanctionsListUrls.UnConsolidated)
        : base(httpClient, ListSource.UnConsolidated, url, new UnXmlParser())
    {
    }
}
