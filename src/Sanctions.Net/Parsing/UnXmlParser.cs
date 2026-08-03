using System.Xml.Linq;
using static Sanctions.Net.Parsing.XmlValues;

namespace Sanctions.Net.Parsing;

/// <summary>Parses the UN Security Council Consolidated List XML.</summary>
public sealed class UnXmlParser : ISanctionsListParser
{
    private const string IndividualElement = "INDIVIDUAL";
    private const string EntityElement = "ENTITY";
    private const string IndividualAliasElement = "INDIVIDUAL_ALIAS";
    private const string EntityAliasElement = "ENTITY_ALIAS";
    private const string AliasNameElement = "ALIAS_NAME";
    private const string OriginalScriptElement = "NAME_ORIGINAL_SCRIPT";
    private const string DataIdElement = "DATAID";
    private const string ReferenceNumberElement = "REFERENCE_NUMBER";
    private static readonly string[] NamePartElements = ["FIRST_NAME", "SECOND_NAME", "THIRD_NAME", "FOURTH_NAME"];

    /// <inheritdoc />
    public SanctionsList Parse(Stream stream, ListSource source)
    {
        var document = XDocument.Load(stream);
        var entities = new List<SanctionedEntity>();
        var skipped = 0;

        ParseRows(document, IndividualElement, IndividualAliasElement, EntityType.Individual, source, entities, ref skipped);
        ParseRows(document, EntityElement, EntityAliasElement, EntityType.Entity, source, entities, ref skipped);

        return new SanctionsList(source, entities, new ParseReport(entities.Count, skipped));
    }

    private static void ParseRows(
        XDocument document,
        string rowElement,
        string aliasElement,
        EntityType type,
        ListSource source,
        List<SanctionedEntity> entities,
        ref int skipped)
    {
        foreach (var row in Descendants(document, rowElement))
        {
            if (TryParseRow(row, aliasElement, type, source, out var entity))
            {
                entities.Add(entity);
            }
            else
            {
                skipped++;
            }
        }
    }

    private static bool TryParseRow(XElement row, string aliasElement, EntityType type, ListSource source, out SanctionedEntity entity)
    {
        entity = null!;

        var name = JoinNameParts(NamePartElements.Select(part => ElementValue(row, part)).ToArray());
        var id = FirstNonEmpty(ElementValue(row, ReferenceNumberElement), ElementValue(row, DataIdElement));

        if (name.Length == 0 || id.Length == 0)
        {
            return false;
        }

        entity = new SanctionedEntity(id, name, CollectAliases(row, aliasElement), type, source);

        return true;
    }

    private static IReadOnlyList<string> CollectAliases(XElement row, string aliasElement)
    {
        var aliases = new List<string>();
        var originalScript = ElementValue(row, OriginalScriptElement);

        if (originalScript.Length > 0)
        {
            aliases.Add(originalScript);
        }

        foreach (var alias in Children(row, aliasElement))
        {
            var aliasName = ElementValue(alias, AliasNameElement);

            if (aliasName.Length > 0)
            {
                aliases.Add(aliasName);
            }
        }

        return aliases;
    }

    private static string FirstNonEmpty(string preferred, string fallback)
        => preferred.Length > 0 ? preferred : fallback;
}
