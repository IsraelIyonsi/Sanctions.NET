namespace Sanctions.Net.Normalization;

/// <summary>A name with its precomputed normalized and token-sorted forms.</summary>
public readonly record struct NormalizedName(string Original, string Normalized, string TokenSortKey)
{
    /// <summary>True when normalization produced nothing comparable.</summary>
    public bool IsEmpty => Normalized.Length == 0;

    /// <summary>Builds the normalized forms for <paramref name="name"/> once, for reuse.</summary>
    public static NormalizedName Create(string name)
    {
        var normalized = NameNormalizer.Normalize(name);

        return new NormalizedName(name, normalized, NameNormalizer.SortTokensOf(normalized));
    }
}
