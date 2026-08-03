using Sanctions.Net.Normalization;

namespace Sanctions.Net.Matching;

/// <summary>Scores how well a query name matches a candidate list name, 0-100.</summary>
public interface INameMatcher
{
    /// <summary>Stable identifier for diagnostics and configuration.</summary>
    string Name { get; }

    /// <summary>Returns a score between 0 and 100 for the query/candidate pair.</summary>
    double Score(NormalizedName query, NormalizedName candidate);
}
