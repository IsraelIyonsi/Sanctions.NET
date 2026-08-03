namespace Sanctions.Net.Providers;

/// <summary>Raised when a loaded sanctions list contains zero entities, which would silently screen nothing.</summary>
public sealed class EmptySanctionsListException : Exception
{
    /// <summary>Creates the exception for <paramref name="list"/> loaded from <paramref name="origin"/> (URL or file path).</summary>
    public EmptySanctionsListException(ListSource list, string origin)
        : base($"The {list} list loaded from {UrlSanitizer.StripQuery(origin)} contained zero entities; refusing to build a screener that would match nothing.")
    {
        List = list;
        Origin = origin;
    }

    /// <summary>The list that came back empty.</summary>
    public ListSource List { get; }

    /// <summary>The URL or file path the list was loaded from.</summary>
    public string Origin { get; }
}
