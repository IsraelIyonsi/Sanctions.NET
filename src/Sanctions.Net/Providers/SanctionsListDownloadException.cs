namespace Sanctions.Net.Providers;

/// <summary>Raised when a sanctions list feed cannot be downloaded.</summary>
public sealed class SanctionsListDownloadException : Exception
{
    /// <summary>Creates the exception for a failed download of <paramref name="source"/>.</summary>
    public SanctionsListDownloadException(ListSource source, string url, Exception innerException)
        : base($"Failed to download the {source} list from {url}.", innerException)
    {
        Source = source;
        Url = url;
    }

    /// <summary>The list that failed to download.</summary>
    public new ListSource Source { get; }

    /// <summary>The URL that was requested.</summary>
    public string Url { get; }
}
