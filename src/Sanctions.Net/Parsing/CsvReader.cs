namespace Sanctions.Net.Parsing;

/// <summary>Minimal RFC 4180-style CSV reader tolerant of the quirks in the OFAC feeds.</summary>
public static class CsvReader
{
    private const char Delimiter = ',';
    private const char Quote = '"';
    private const char CarriageReturn = '\r';
    private const char LineFeed = '\n';
    private const int EndOfInput = -1;

    /// <summary>Reads CSV records, handling quoted fields, escaped quotes and embedded newlines.</summary>
    public static IEnumerable<string[]> ReadRecords(TextReader reader)
    {
        var fields = new List<string>();
        var field = new System.Text.StringBuilder();
        var inQuotes = false;
        var fieldStarted = false;

        int raw;

        while ((raw = reader.Read()) != EndOfInput)
        {
            var ch = (char)raw;

            if (inQuotes)
            {
                if (ch == Quote)
                {
                    if (reader.Peek() == Quote)
                    {
                        field.Append(Quote);
                        reader.Read();
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(ch);
                }

                continue;
            }

            switch (ch)
            {
                case Quote when !fieldStarted:
                    inQuotes = true;
                    fieldStarted = true;
                    break;
                case Delimiter:
                    fields.Add(field.ToString());
                    field.Clear();
                    fieldStarted = false;
                    break;
                case CarriageReturn:
                    if (reader.Peek() == LineFeed)
                    {
                        reader.Read();
                    }

                    if (TryCompleteRecord(fields, field, out var fromCr))
                    {
                        yield return fromCr;
                    }

                    fieldStarted = false;
                    break;
                case LineFeed:
                    if (TryCompleteRecord(fields, field, out var fromLf))
                    {
                        yield return fromLf;
                    }

                    fieldStarted = false;
                    break;
                default:
                    field.Append(ch);
                    fieldStarted = true;
                    break;
            }
        }

        if (TryCompleteRecord(fields, field, out var last))
        {
            yield return last;
        }
    }

    private static bool TryCompleteRecord(List<string> fields, System.Text.StringBuilder field, out string[] record)
    {
        fields.Add(field.ToString());
        field.Clear();

        var isBlankLine = fields.Count == 1 && fields[0].Length == 0;
        record = isBlankLine ? [] : fields.ToArray();
        fields.Clear();

        return !isBlankLine;
    }
}
