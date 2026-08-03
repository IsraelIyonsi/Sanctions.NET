using Sanctions.Net.Normalization;

namespace Sanctions.Net.Matching;

/// <summary>Matches only when the normalized forms are identical.</summary>
public sealed class ExactNormalizedMatcher : INameMatcher
{
    private const string MatcherName = "exact-normalized";

    /// <inheritdoc />
    public string Name => MatcherName;

    /// <inheritdoc />
    public double Score(NormalizedName query, NormalizedName candidate)
        => !query.IsEmpty
           && !candidate.IsEmpty
           && string.Equals(query.Normalized, candidate.Normalized, StringComparison.Ordinal)
            ? ScreeningDefaults.MaxScore
            : ScreeningDefaults.MinScore;
}
