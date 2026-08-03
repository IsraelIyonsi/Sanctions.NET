namespace Sanctions.Net;

/// <summary>Default values used across the screening pipeline.</summary>
public static class ScreeningDefaults
{
    /// <summary>Minimum score (0-100) for a candidate to count as a match.</summary>
    public const double DefaultThreshold = 85.0;

    /// <summary>Score assigned to a perfect match.</summary>
    public const double MaxScore = 100.0;

    /// <summary>Score assigned when there is no similarity at all.</summary>
    public const double MinScore = 0.0;
}
