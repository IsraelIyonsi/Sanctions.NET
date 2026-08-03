using System.Text;

namespace Sanctions.Net.Parsing;

/// <summary>Parses the OFAC SDN / Consolidated CSV format (sdn.csv, cons_prim.csv).</summary>
public sealed class OfacCsvParser : ISanctionsListParser
{
    private const int RequiredColumnCount = 12;
    private const int EntityNumberColumn = 0;
    private const int NameColumn = 1;
    private const int TypeColumn = 2;
    private const int RemarksColumn = 11;
    private const string NullFieldToken = "-0-";
    private const string IndividualTypeToken = "individual";
    private const string VesselTypeToken = "vessel";
    private const string AircraftTypeToken = "aircraft";
    private const string RemarkSeparator = "; ";
    private static readonly string[] AliasPrefixes = ["a.k.a. '", "f.k.a. '", "n.k.a. '"];

    /// <inheritdoc />
    public SanctionsList Parse(Stream stream, ListSource source)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var entities = new List<SanctionedEntity>();
        var skipped = 0;

        foreach (var record in CsvReader.ReadRecords(reader))
        {
            if (TryParseRow(record, source, out var entity))
            {
                entities.Add(entity);
            }
            else
            {
                skipped++;
            }
        }

        return new SanctionsList(source, entities, new ParseReport(entities.Count, skipped));
    }

    private static bool TryParseRow(string[] record, ListSource source, out SanctionedEntity entity)
    {
        entity = null!;

        if (record.Length < RequiredColumnCount)
        {
            return false;
        }

        var id = CleanField(record[EntityNumberColumn]);
        var name = CleanField(record[NameColumn]);

        if (id.Length == 0 || name.Length == 0 || !id.All(char.IsAsciiDigit))
        {
            return false;
        }

        var type = MapType(CleanField(record[TypeColumn]));
        var aliases = ExtractAliases(CleanField(record[RemarksColumn]));

        entity = new SanctionedEntity(id, name, aliases, type, source);

        return true;
    }

    private static string CleanField(string field)
    {
        var trimmed = field.Trim();

        return trimmed == NullFieldToken ? string.Empty : trimmed;
    }

    private static EntityType MapType(string type) => type.ToLowerInvariant() switch
    {
        IndividualTypeToken => EntityType.Individual,
        VesselTypeToken => EntityType.Vessel,
        AircraftTypeToken => EntityType.Aircraft,
        _ => EntityType.Entity,
    };

    private static IReadOnlyList<string> ExtractAliases(string remarks)
    {
        if (remarks.Length == 0)
        {
            return [];
        }

        var aliases = new List<string>();

        foreach (var part in remarks.Split(RemarkSeparator))
        {
            if (TryExtractAlias(part, out var alias))
            {
                aliases.Add(alias);
            }
        }

        return aliases;
    }

    private static bool TryExtractAlias(string remarkPart, out string alias)
    {
        alias = string.Empty;

        foreach (var prefix in AliasPrefixes)
        {
            if (!remarkPart.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var candidate = remarkPart[prefix.Length..].TrimEnd('.').TrimEnd();

            if (candidate.EndsWith('\''))
            {
                alias = candidate[..^1];

                return alias.Length > 0;
            }
        }

        return false;
    }
}
