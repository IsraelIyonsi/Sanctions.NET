using Sanctions.Net.Parsing;

namespace Sanctions.Net.Tests.Parsing;

public class EuXmlParserTests
{
    [Fact]
    public void Rejects_documents_containing_dtds()
    {
        const string xmlWithDtd = "<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e \"v\">]><export></export>";
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xmlWithDtd));

        Assert.Throws<System.Xml.XmlException>(() => new EuXmlParser().Parse(stream, ListSource.EuConsolidated));
    }

    private static SanctionsList ParseFixture()
    {
        using var stream = TestFixtures.OpenRead(TestFixtures.EuConsolidatedSample);

        return new EuXmlParser().Parse(stream, ListSource.EuConsolidated);
    }

    [Fact]
    public void Parses_sanction_entities_and_skips_nameless_ones()
    {
        var list = ParseFixture();

        Assert.Equal(4, list.Entities.Count);
        Assert.Equal(1, list.Report.SkippedCount);
        Assert.Equal(5, list.Report.TotalRows);
    }

    [Fact]
    public void Uses_the_strong_alias_as_primary_name_and_the_rest_as_aliases()
    {
        var rosoboronexport = ParseFixture().Entities.Single(e => e.ListEntryId == "EU.34.56");

        Assert.Equal("ROSOBORONEXPORT JSC", rosoboronexport.PrimaryName);
        Assert.Equal(new[] { "Rosoboroneksport OAO" }, rosoboronexport.Aliases);
    }

    [Theory]
    [InlineData("EU.27.28", EntityType.Individual)]
    [InlineData("EU.34.56", EntityType.Entity)]
    public void Maps_subject_type_codes(string id, EntityType expected)
        => Assert.Equal(expected, ParseFixture().Entities.Single(e => e.ListEntryId == id).Type);

    [Fact]
    public void Builds_whole_name_from_parts_when_whole_name_attribute_is_empty()
    {
        var nunez = ParseFixture().Entities.Single(e => e.ListEntryId == "EU.99.01");

        Assert.Equal("Óscar NÚÑEZ", nunez.PrimaryName);
    }

    [Fact]
    public void Falls_back_to_logical_id_when_eu_reference_number_is_missing()
    {
        var list = ParseFixture();

        Assert.Contains(list.Entities, e => e.ListEntryId == "803" && e.PrimaryName == "Test Person");
    }

    [Fact]
    public void Stamps_entities_with_the_eu_source()
        => Assert.All(ParseFixture().Entities, e => Assert.Equal(ListSource.EuConsolidated, e.Source));
}
