namespace Sanctions.Net.Providers;

/// <summary>Provider for the OFAC Consolidated (non-SDN) list (CONS_PRIM.CSV plus CONS_ALT.CSV).</summary>
public sealed class OfacConsolidatedProvider : OfacCsvListProvider
{
    /// <summary>Creates the provider, optionally pointing at mirrors of the consolidated CSV files.</summary>
    public OfacConsolidatedProvider(
        HttpClient httpClient,
        string url = SanctionsListUrls.OfacConsolidated,
        string altUrl = SanctionsListUrls.OfacConsolidatedAlt)
        : base(httpClient, ListSource.OfacConsolidated, url, altUrl)
    {
    }
}
