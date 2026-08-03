namespace Sanctions.Net;

/// <summary>A single designated party parsed from a sanctions list.</summary>
public sealed record SanctionedEntity(
    string ListEntryId,
    string PrimaryName,
    IReadOnlyList<string> Aliases,
    EntityType Type,
    ListSource Source)
{
    /// <summary>The primary name followed by every alias.</summary>
    public IEnumerable<string> AllNames
    {
        get
        {
            yield return PrimaryName;

            foreach (var alias in Aliases)
            {
                yield return alias;
            }
        }
    }
}
