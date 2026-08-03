namespace Sanctions.Net.Providers;

internal static class UrlSanitizer
{
    private const char QueryDelimiter = '?';

    internal static string StripQuery(string url)
    {
        var queryStart = url.IndexOf(QueryDelimiter);

        return queryStart < 0 ? url : url[..queryStart];
    }
}
