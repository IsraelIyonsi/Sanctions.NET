using System.Xml.Linq;
using static Sanctions.Net.Parsing.XmlValues;

namespace Sanctions.Net.Parsing;

/// <summary>Parses the EU Consolidated Financial Sanctions List XML (FSF export format).</summary>
public sealed class EuXmlParser : ISanctionsListParser
{
    private const string SanctionEntityElement = "sanctionEntity";
    private const string NameAliasElement = "nameAlias";
    private const string SubjectTypeElement = "subjectType";
    private const string WholeNameAttribute = "wholeName";
    private const string FirstNameAttribute = "firstName";
    private const string MiddleNameAttribute = "middleName";
    private const string LastNameAttribute = "lastName";
    private const string StrongAttribute = "strong";
    private const string CodeAttribute = "code";
    private const string EuReferenceNumberAttribute = "euReferenceNumber";
    private const string LogicalIdAttribute = "logicalId";
    private const string PersonCode = "person";
    private const string EnterpriseCode = "enterprise";
    private const string StrongTrueValue = "true";

    /// <inheritdoc />
    public SanctionsList Parse(Stream stream, ListSource source)
    {
        var document = SecureXml.Load(stream);
        var entities = new List<SanctionedEntity>();
        var skipped = 0;

        foreach (var row in Descendants(document, SanctionEntityElement))
        {
            if (TryParseRow(row, source, out var entity))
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

    private static bool TryParseRow(XElement row, ListSource source, out SanctionedEntity entity)
    {
        entity = null!;

        var id = AttributeValue(row, EuReferenceNumberAttribute);

        if (id.Length == 0)
        {
            id = AttributeValue(row, LogicalIdAttribute);
        }

        var names = CollectNames(row);

        if (id.Length == 0 || names.Count == 0)
        {
            return false;
        }

        var primaryIndex = names.FindIndex(n => n.IsStrong);

        if (primaryIndex < 0)
        {
            primaryIndex = 0;
        }

        var aliases = names
            .Where((_, index) => index != primaryIndex)
            .Select(n => n.Value)
            .ToArray();

        entity = new SanctionedEntity(id, names[primaryIndex].Value, aliases, MapType(row), source);

        return true;
    }

    private static List<(string Value, bool IsStrong)> CollectNames(XElement row)
    {
        var names = new List<(string, bool)>();

        foreach (var alias in Children(row, NameAliasElement))
        {
            var wholeName = AttributeValue(alias, WholeNameAttribute);

            if (wholeName.Length == 0)
            {
                wholeName = JoinNameParts(
                    AttributeValue(alias, FirstNameAttribute),
                    AttributeValue(alias, MiddleNameAttribute),
                    AttributeValue(alias, LastNameAttribute));
            }

            if (wholeName.Length > 0)
            {
                var isStrong = string.Equals(AttributeValue(alias, StrongAttribute), StrongTrueValue, StringComparison.OrdinalIgnoreCase);
                names.Add((wholeName, isStrong));
            }
        }

        return names;
    }

    private static EntityType MapType(XElement row)
    {
        var subjectType = Children(row, SubjectTypeElement).FirstOrDefault();
        var code = subjectType is null ? string.Empty : AttributeValue(subjectType, CodeAttribute);

        return code.ToLowerInvariant() switch
        {
            PersonCode => EntityType.Individual,
            EnterpriseCode => EntityType.Entity,
            _ => EntityType.Unknown,
        };
    }
}
