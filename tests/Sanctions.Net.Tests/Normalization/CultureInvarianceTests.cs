using System.Globalization;
using Sanctions.Net.Matching;
using Sanctions.Net.Normalization;

namespace Sanctions.Net.Tests.Normalization;

public class CultureInvarianceTests
{
    [Fact]
    public void Normalization_and_matching_stay_invariant_under_turkish_culture()
    {
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.Equal("istanbul incorporated", NameNormalizer.Normalize("ISTANBUL INCORPORATED"));
            Assert.Equal("adanali", NameNormalizer.Normalize("ADANALI"));

            var score = new ExactNormalizedMatcher().Score(
                NormalizedName.Create("DIRECTORATE OF INTELLIGENCE"),
                NormalizedName.Create("directorate of intelligence"));

            Assert.Equal(ScreeningDefaults.MaxScore, score);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
