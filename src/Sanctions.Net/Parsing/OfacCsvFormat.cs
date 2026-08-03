namespace Sanctions.Net.Parsing;

internal static class OfacCsvFormat
{
    internal const string NullFieldToken = "-0-";

    internal static string Clean(string field)
    {
        var trimmed = field.Trim();

        return trimmed == NullFieldToken ? string.Empty : trimmed;
    }

    internal static bool IsEntityNumber(string value)
        => value.Length > 0 && value.All(char.IsAsciiDigit);
}
