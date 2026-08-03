using Sanctions.Net.Matching;

namespace Sanctions.Net.Tests;

public class ScreeningOptionsTests
{
    [Fact]
    public void Defaults_match_the_documented_screening_contract()
    {
        var options = new ScreeningOptions();

        Assert.Equal(ScreeningDefaults.DefaultThreshold, options.Threshold);
        Assert.Equal(85.0, ScreeningDefaults.DefaultThreshold);
        Assert.Null(options.HttpClient);
        Assert.Equal(
            [ListSource.OfacSdn, ListSource.OfacConsolidated, ListSource.UnConsolidated, ListSource.EuConsolidated],
            options.Sources);
    }

    [Fact]
    public void Default_matchers_are_exact_token_sort_and_jaro_winkler()
    {
        var options = new ScreeningOptions();

        Assert.Collection(
            options.Matchers,
            m => Assert.IsType<ExactNormalizedMatcher>(m),
            m => Assert.IsType<TokenSortMatcher>(m),
            m => Assert.IsType<JaroWinklerMatcher>(m));
    }

    [Fact]
    public void Default_urls_point_at_the_official_public_feeds()
    {
        Assert.Equal("https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/SDN.CSV", SanctionsListUrls.OfacSdn);
        Assert.Equal("https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/ALT.CSV", SanctionsListUrls.OfacSdnAlt);
        Assert.Equal("https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/CONS_PRIM.CSV", SanctionsListUrls.OfacConsolidated);
        Assert.Equal("https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/CONS_ALT.CSV", SanctionsListUrls.OfacConsolidatedAlt);
        Assert.Equal("https://scsanctions.un.org/resources/xml/en/consolidated.xml", SanctionsListUrls.UnConsolidated);
        Assert.Equal("https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content?token=dG9rZW4tMjAxNw", SanctionsListUrls.EuConsolidated);
    }

    [Fact]
    public void Alt_url_overrides_default_to_null()
    {
        var options = new ScreeningOptions();

        Assert.Null(options.OfacSdnAltUrl);
        Assert.Null(options.OfacConsolidatedAltUrl);
    }
}
