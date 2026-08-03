namespace Sanctions.Net;

/// <summary>The kind of subject a sanctions list entry designates.</summary>
public enum EntityType
{
    /// <summary>The list did not specify a recognizable type.</summary>
    Unknown,

    /// <summary>A natural person.</summary>
    Individual,

    /// <summary>An organisation, company or other legal entity.</summary>
    Entity,

    /// <summary>A vessel.</summary>
    Vessel,

    /// <summary>An aircraft.</summary>
    Aircraft,
}
