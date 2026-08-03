using Sanctions.Net.Matching;
using Sanctions.Net.Normalization;

namespace Sanctions.Net.Tests.Matching;

public class NameMatcherTests
{
    private static double Score(INameMatcher matcher, string query, string candidate)
        => matcher.Score(NormalizedName.Create(query), NormalizedName.Create(candidate));

    public static TheoryData<string, string, double> ExactScenarios => new()
    {
        { "Ayman al-Zawahiri", "AYMAN AL-ZAWAHIRI", 100 },
        { "Núñez, José", "Nunez Jose", 100 },
        { "O'Brien", "O’BRIEN", 100 },
        { "Ayman al-Zawahiri", "Zawahiri Ayman", 0 },
        { "Ayman Zawahiri", "Ayman Zawahiry", 0 },
        { "putin", "PUTIN", 100 },
        { "", "", 0 },
        { "", "PUTIN", 0 },
        { "أيمن الظواهري", "أيمن الظواهري", 100 },
    };

    [Theory]
    [MemberData(nameof(ExactScenarios))]
    public void ExactNormalizedMatcher_scores_only_identical_normalized_names(string query, string candidate, double expected)
        => Assert.Equal(expected, Score(new ExactNormalizedMatcher(), query, candidate));

    public static TheoryData<string, string, double> TokenSortScenarios => new()
    {
        { "AL-ZAWAHIRI AYMAN", "Ayman al-Zawahiri", 100 },
        { "ZAWAHIRI, Ayman", "Ayman ZAWAHIRI", 100 },
        { "José Núñez", "NUNEZ, Jose", 100 },
        { "Vladimir Vladimirovich Putin", "PUTIN, Vladimir Vladimirovich", 100 },
        { "Ayman Zawahiri", "Ayman Zawahiry", 0 },
        { "Vladimir Putin", "Vladimir Vladimirovich Putin", 0 },
        { "putin", "putin", 100 },
        { "", "", 0 },
        { "putin", "", 0 },
    };

    [Theory]
    [MemberData(nameof(TokenSortScenarios))]
    public void TokenSortMatcher_scores_reordered_names(string query, string candidate, double expected)
        => Assert.Equal(expected, Score(new TokenSortMatcher(), query, candidate));

    [Theory]
    [InlineData("Ayman Zawahiri", "Ayman Zawahiri", 100)]
    [InlineData("", "Ayman Zawahiri", 0)]
    [InlineData("Ayman Zawahiri", "", 0)]
    [InlineData("", "", 0)]
    public void JaroWinklerMatcher_scores_exact_and_empty_bounds(string query, string candidate, double expected)
        => Assert.Equal(expected, Score(new JaroWinklerMatcher(), query, candidate));

    [Fact]
    public void JaroWinklerMatcher_scores_close_misspellings_above_default_threshold()
    {
        var score = Score(new JaroWinklerMatcher(), "Ayman al-Zawahiry", "Ayman al-Zawahiri");

        Assert.True(score >= ScreeningDefaults.DefaultThreshold, $"expected >= {ScreeningDefaults.DefaultThreshold}, got {score}");
    }

    [Fact]
    public void JaroWinklerMatcher_survives_token_reordering_via_token_sort_key()
    {
        var reorderedAndMisspelled = Score(new JaroWinklerMatcher(), "ZAWAHIRY AYMAN", "Ayman Zawahiri");

        Assert.True(reorderedAndMisspelled >= ScreeningDefaults.DefaultThreshold, $"got {reorderedAndMisspelled}");
    }

    [Fact]
    public void JaroWinklerMatcher_scores_unrelated_names_below_default_threshold()
    {
        var score = Score(new JaroWinklerMatcher(), "John Smith", "Ayman al-Zawahiri");

        Assert.True(score < ScreeningDefaults.DefaultThreshold, $"got {score}");
    }

    [Theory]
    [InlineData(typeof(ExactNormalizedMatcher), "exact-normalized")]
    [InlineData(typeof(TokenSortMatcher), "token-sort")]
    [InlineData(typeof(JaroWinklerMatcher), "jaro-winkler")]
    public void Matchers_expose_stable_names(Type matcherType, string expectedName)
    {
        var matcher = (INameMatcher)Activator.CreateInstance(matcherType)!;

        Assert.Equal(expectedName, matcher.Name);
    }
}
