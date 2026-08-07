namespace Sanctions.Net.Providers;

/// <summary>Raised when a sanctions list feed cannot be downloaded or read.</summary>
public sealed class SanctionsListDownloadException : Exception
{
    /// <summary>Creates the exception for a failed download of <paramref name="list"/>.</summary>
    public SanctionsListDownloadException(ListSource list, string url, Exception innerException)
        : base(BuildMessage(list, url), innerException)
    {
        List = list;
        Url = url;
    }

    /// <summary>Creates the exception with an explicit <paramref name="reason"/> instead of an inner exception.</summary>
    public SanctionsListDownloadException(ListSource list, string url, string reason)
        : base($"{BuildMessage(list, url)} {reason}")
    {
        List = list;
        Url = url;
    }

    /// <summary>The list that failed to download.</summary>
    public ListSource List { get; }

    /// <summary>
    /// The URL that was requested, including any query string or access token; the exception message
    /// is sanitized, but this raw value is not, so avoid logging it where tokens must not appear.
    /// </summary>
    public string Url { get; }

    private static string BuildMessage(ListSource list, string url)
        => $"Failed to download the {list} list from {UrlSanitizer.StripQuery(url)}.";
}
