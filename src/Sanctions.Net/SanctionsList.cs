namespace Sanctions.Net;

/// <summary>The parsed contents of one sanctions list.</summary>
public sealed record SanctionsList(
    ListSource Source,
    IReadOnlyList<SanctionedEntity> Entities,
    ParseReport Report);
