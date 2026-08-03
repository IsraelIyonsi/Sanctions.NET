using Sanctions.Net.Normalization;

namespace Sanctions.Net.Matching;

/// <summary>Fuzzy matcher scoring the better of the normalized and token-sorted Jaro-Winkler similarities.</summary>
public sealed class JaroWinklerMatcher : INameMatcher
{
    private const string MatcherName = "jaro-winkler";

    /// <inheritdoc />
    public string Name => MatcherName;

    /// <inheritdoc />
    public double Score(NormalizedName query, NormalizedName candidate)
    {
        if (query.IsEmpty || candidate.IsEmpty)
        {
            return ScreeningDefaults.MinScore;
        }

        var direct = JaroWinkler.Similarity(query.Normalized, candidate.Normalized);
        var tokenSorted = JaroWinkler.Similarity(query.TokenSortKey, candidate.TokenSortKey);

        return Math.Max(direct, tokenSorted) * ScreeningDefaults.MaxScore;
    }
}
