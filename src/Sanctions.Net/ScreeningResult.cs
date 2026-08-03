namespace Sanctions.Net;

/// <summary>The outcome of screening one name, with matches ordered by score descending.</summary>
public sealed record ScreeningResult(string Query, IReadOnlyList<ScreeningMatch> Matches)
{
    /// <summary>True when at least one list entry scored at or above the threshold.</summary>
    public bool IsMatch => Matches.Count > 0;
}
