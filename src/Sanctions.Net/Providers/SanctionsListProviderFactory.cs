using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>Creates the provider or parser for a given list source.</summary>
public static class SanctionsListProviderFactory
{
    /// <summary>Creates the provider for <paramref name="source"/>, honouring URL overrides in <paramref name="options"/>.</summary>
    public static ISanctionsListProvider Create(ListSource source, HttpClient httpClient, ScreeningOptions options) => source switch
    {
        ListSource.OfacSdn => new OfacSdnProvider(
            httpClient,
            options.OfacSdnUrl ?? SanctionsListUrls.OfacSdn,
            options.OfacSdnAltUrl ?? SanctionsListUrls.OfacSdnAlt),
        ListSource.OfacConsolidated => new OfacConsolidatedProvider(
            httpClient,
            options.OfacConsolidatedUrl ?? SanctionsListUrls.OfacConsolidated,
            options.OfacConsolidatedAltUrl ?? SanctionsListUrls.OfacConsolidatedAlt),
        ListSource.UnConsolidated => new UnConsolidatedProvider(httpClient, options.UnConsolidatedUrl ?? SanctionsListUrls.UnConsolidated),
        ListSource.EuConsolidated => new EuConsolidatedProvider(httpClient, options.EuConsolidatedUrl ?? SanctionsListUrls.EuConsolidated),
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
    };

    /// <summary>Creates the parser that understands the file format of <paramref name="source"/>.</summary>
    public static ISanctionsListParser CreateParser(ListSource source) => source switch
    {
        ListSource.OfacSdn or ListSource.OfacConsolidated => new OfacCsvParser(),
        ListSource.UnConsolidated => new UnXmlParser(),
        ListSource.EuConsolidated => new EuXmlParser(),
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
    };
}
