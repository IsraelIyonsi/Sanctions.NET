using System.Xml;
using System.Xml.Linq;

namespace Sanctions.Net.Parsing;

internal static class SecureXml
{
    private const long MaxXmlCharacters = 512L * 1024 * 1024;

    internal static XDocument Load(Stream stream)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxXmlCharacters,
        };

        using var reader = XmlReader.Create(stream, settings);

        return XDocument.Load(reader);
    }
}
