namespace Sanctions.Net;

/// <summary>Counts of rows parsed and rows skipped as malformed for one list.</summary>
public sealed record ParseReport(int ParsedCount, int SkippedCount)
{
    /// <summary>Total rows encountered, valid and malformed.</summary>
    public int TotalRows => ParsedCount + SkippedCount;
}
