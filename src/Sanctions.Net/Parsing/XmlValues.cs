using System.Xml.Linq;

namespace Sanctions.Net.Parsing;

internal static class XmlValues
{
    internal static string ElementValue(XElement parent, string localName)
        => Children(parent, localName).FirstOrDefault()?.Value.Trim() ?? string.Empty;

    internal static string AttributeValue(XElement element, string localName)
        => element.Attributes().FirstOrDefault(a => a.Name.LocalName == localName)?.Value.Trim() ?? string.Empty;

    internal static IEnumerable<XElement> Children(XElement parent, string localName)
        => parent.Elements().Where(e => e.Name.LocalName == localName);

    internal static IEnumerable<XElement> Descendants(XContainer container, string localName)
        => container.Descendants().Where(e => e.Name.LocalName == localName);

    internal static string JoinNameParts(params string[] parts)
        => string.Join(' ', parts.Where(p => p.Length > 0));
}
