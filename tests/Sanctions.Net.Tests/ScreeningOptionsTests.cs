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
        Assert.Equal("https://www.treasury.gov/ofac/downloads/sdn.csv", SanctionsListUrls.OfacSdn);
        Assert.Equal("https://www.treasury.gov/ofac/downloads/consolidated/cons_prim.csv", SanctionsListUrls.OfacConsolidated);
        Assert.Equal("https://scsanctions.un.org/resources/xml/en/consolidated.xml", SanctionsListUrls.UnConsolidated);
        Assert.StartsWith("https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content", SanctionsListUrls.EuConsolidated);
    }
}
