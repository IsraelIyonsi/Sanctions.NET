namespace Sanctions.Net;

/// <summary>One list entry that scored at or above the screening threshold.</summary>
public sealed record ScreeningMatch(
    ListSource ListSource,
    string MatchedName,
    double Score,
    EntityType EntityType,
    string ListEntryId,
    IReadOnlyList<string> Aliases);
