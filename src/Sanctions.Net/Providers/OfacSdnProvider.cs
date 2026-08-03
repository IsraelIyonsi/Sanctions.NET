namespace Sanctions.Net.Providers;

/// <summary>Provider for the OFAC Specially Designated Nationals list (SDN.CSV plus ALT.CSV).</summary>
public sealed class OfacSdnProvider : OfacCsvListProvider
{
    /// <summary>Creates the provider, optionally pointing at mirrors of the SDN and ALT CSV files.</summary>
    public OfacSdnProvider(
        HttpClient httpClient,
        string url = SanctionsListUrls.OfacSdn,
        string altUrl = SanctionsListUrls.OfacSdnAlt)
        : base(httpClient, ListSource.OfacSdn, url, altUrl)
    {
    }
}
