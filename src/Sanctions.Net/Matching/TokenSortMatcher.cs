using Sanctions.Net.Normalization;

namespace Sanctions.Net.Matching;

/// <summary>Matches names that are identical once tokens are sorted, catching reordered names.</summary>
public sealed class TokenSortMatcher : INameMatcher
{
    private const string MatcherName = "token-sort";

    /// <inheritdoc />
    public string Name => MatcherName;

    /// <inheritdoc />
    public double Score(NormalizedName query, NormalizedName candidate)
        => !query.IsEmpty
           && !candidate.IsEmpty
           && string.Equals(query.TokenSortKey, candidate.TokenSortKey, StringComparison.Ordinal)
            ? ScreeningDefaults.MaxScore
            : ScreeningDefaults.MinScore;
}
