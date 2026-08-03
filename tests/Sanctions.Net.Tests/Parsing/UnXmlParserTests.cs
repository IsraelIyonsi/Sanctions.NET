using Sanctions.Net.Parsing;

namespace Sanctions.Net.Tests.Parsing;

public class UnXmlParserTests
{
    [Fact]
    public void Rejects_documents_containing_dtds()
    {
        const string xmlWithDtd = "<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e \"v\">]><CONSOLIDATED_LIST></CONSOLIDATED_LIST>";
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xmlWithDtd));

        Assert.Throws<System.Xml.XmlException>(() => new UnXmlParser().Parse(stream, ListSource.UnConsolidated));
    }

    private static SanctionsList ParseFixture()
    {
        using var stream = TestFixtures.OpenRead(TestFixtures.UnConsolidatedSample);

        return new UnXmlParser().Parse(stream, ListSource.UnConsolidated);
    }

    [Fact]
    public void Parses_individuals_and_entities_and_skips_nameless_rows()
    {
        var list = ParseFixture();

        Assert.Equal(5, list.Entities.Count);
        Assert.Equal(2, list.Report.SkippedCount);
        Assert.Equal(7, list.Report.TotalRows);
    }

    [Fact]
    public void Joins_name_parts_into_the_primary_name()
    {
        var list = ParseFixture();

        Assert.Contains(list.Entities, e => e.PrimaryName == "AIMAN MUHAMMED RABI AL-ZAWAHIRI");
        Assert.Contains(list.Entities, e => e.PrimaryName == "ABU BAKR AL BAGHDADI");
    }

    [Fact]
    public void Prefers_reference_number_over_data_id()
    {
        var zawahiri = ParseFixture().Entities.Single(e => e.PrimaryName == "AIMAN MUHAMMED RABI AL-ZAWAHIRI");

        Assert.Equal("QDi.006", zawahiri.ListEntryId);
    }

    [Fact]
    public void Collects_aliases_and_original_script_and_drops_empty_alias_names()
    {
        var list = ParseFixture();
        var zawahiri = list.Entities.Single(e => e.ListEntryId == "QDi.006");
        var salah = list.Entities.Single(e => e.ListEntryId == "QDi.303");

        Assert.Equal(new[] { "أيمن محمد ربيع الظواهري", "Ayman Al-Zawahari", "The Doctor" }, zawahiri.Aliases);
        Assert.Empty(salah.Aliases);
    }

    [Theory]
    [InlineData("QDi.006", EntityType.Individual)]
    [InlineData("QDe.004", EntityType.Entity)]
    public void Maps_individuals_and_entities_to_their_types(string id, EntityType expected)
        => Assert.Equal(expected, ParseFixture().Entities.Single(e => e.ListEntryId == id).Type);

    [Fact]
    public void Entity_aliases_are_parsed_for_organisations()
    {
        var alQaida = ParseFixture().Entities.Single(e => e.ListEntryId == "QDe.004");

        Assert.Equal(new[] { "The Base" }, alQaida.Aliases);
    }
}
