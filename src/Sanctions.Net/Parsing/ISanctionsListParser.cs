namespace Sanctions.Net.Parsing;

/// <summary>Parses one sanctions list format into entities, skipping malformed rows.</summary>
public interface ISanctionsListParser
{
    /// <summary>Parses the stream, stamping every entity with <paramref name="source"/>.</summary>
    SanctionsList Parse(Stream stream, ListSource source);
}
