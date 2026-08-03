using Sanctions.Net.Matching;

namespace Sanctions.Net;

/// <summary>Configuration for building a <see cref="SanctionsScreener"/>.</summary>
public sealed class ScreeningOptions
{
    /// <summary>Every supported list, screened by default.</summary>
    public static readonly IReadOnlyList<ListSource> AllSources =
    [
        ListSource.OfacSdn,
        ListSource.OfacConsolidated,
        ListSource.UnConsolidated,
        ListSource.EuConsolidated,
    ];

    /// <summary>Minimum score (0-100) for a candidate to be reported as a match.</summary>
    public double Threshold { get; init; } = ScreeningDefaults.DefaultThreshold;

    /// <summary>Matchers to run; the best score across them wins.</summary>
    public IReadOnlyList<INameMatcher> Matchers { get; init; } = CreateDefaultMatchers();

    /// <summary>Lists to download and screen against.</summary>
    public IReadOnlyList<ListSource> Sources { get; init; } = AllSources;

    /// <summary>Injected client (IHttpClientFactory-friendly); the screener creates its own when null.</summary>
    public HttpClient? HttpClient { get; init; }

    /// <summary>Override for the OFAC SDN feed URL.</summary>
    public string? OfacSdnUrl { get; init; }

    /// <summary>Override for the OFAC SDN alternate names (ALT.CSV) feed URL.</summary>
    public string? OfacSdnAltUrl { get; init; }

    /// <summary>Override for the OFAC Consolidated (non-SDN) feed URL.</summary>
    public string? OfacConsolidatedUrl { get; init; }

    /// <summary>Override for the OFAC Consolidated alternate names (CONS_ALT.CSV) feed URL.</summary>
    public string? OfacConsolidatedAltUrl { get; init; }

    /// <summary>Override for the UN Consolidated feed URL.</summary>
    public string? UnConsolidatedUrl { get; init; }

    /// <summary>Override for the EU feed URL, e.g. with an organisation-specific token.</summary>
    public string? EuConsolidatedUrl { get; init; }

    private static INameMatcher[] CreateDefaultMatchers() =>
    [
        new ExactNormalizedMatcher(),
        new TokenSortMatcher(),
        new JaroWinklerMatcher(),
    ];
}
