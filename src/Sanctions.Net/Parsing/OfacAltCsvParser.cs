using System.Text;

namespace Sanctions.Net.Parsing;

/// <summary>Parses the OFAC alternate names CSV format (ALT.CSV, CONS_ALT.CSV).</summary>
public sealed class OfacAltCsvParser
{
    private const int RequiredColumnCount = 4;
    private const int EntityNumberColumn = 0;
    private const int AltNameColumn = 3;

    /// <summary>Parses alternate name rows into a lookup keyed by entity number, skipping malformed rows.</summary>
    public OfacAltParseResult Parse(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var aliases = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var parsed = 0;
        var skipped = 0;

        foreach (var record in CsvReader.ReadRecords(reader))
        {
            if (record.Length < RequiredColumnCount)
            {
                skipped++;
                continue;
            }

            var entityNumber = OfacCsvFormat.Clean(record[EntityNumberColumn]);
            var altName = OfacCsvFormat.Clean(record[AltNameColumn]);

            if (!OfacCsvFormat.IsEntityNumber(entityNumber) || altName.Length == 0)
            {
                skipped++;
                continue;
            }

            if (!aliases.TryGetValue(entityNumber, out var names))
            {
                names = [];
                aliases[entityNumber] = names;
            }

            names.Add(altName);
            parsed++;
        }

        var lookup = aliases.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value, StringComparer.Ordinal);

        return new OfacAltParseResult(lookup, parsed, skipped);
    }
}

/// <summary>Alternate names grouped by entity number, with parse counts.</summary>
public sealed record OfacAltParseResult(
    IReadOnlyDictionary<string, IReadOnlyList<string>> AliasesByEntityNumber,
    int ParsedCount,
    int SkippedCount);
