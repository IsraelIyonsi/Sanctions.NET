using Sanctions.Net.Parsing;

namespace Sanctions.Net.Tests.Parsing;

public class OfacCsvParserTests
{
    private static SanctionsList ParseFixture(ListSource source = ListSource.OfacSdn)
    {
        using var stream = TestFixtures.OpenRead(TestFixtures.OfacSdnSample);

        return new OfacCsvParser().Parse(stream, source);
    }

    [Fact]
    public void Parses_valid_rows_and_skips_malformed_ones()
    {
        var list = ParseFixture();

        Assert.Equal(10, list.Entities.Count);
        Assert.Equal(2, list.Report.SkippedCount);
        Assert.Equal(12, list.Report.TotalRows);
        Assert.Equal(10, list.Report.ParsedCount);
    }

    [Fact]
    public void Stamps_every_entity_with_the_requested_source()
    {
        var list = ParseFixture(ListSource.OfacConsolidated);

        Assert.All(list.Entities, entity => Assert.Equal(ListSource.OfacConsolidated, entity.Source));
        Assert.Equal(ListSource.OfacConsolidated, list.Source);
    }

    [Theory]
    [InlineData("2676", "ZAWAHIRI, Ayman", EntityType.Individual)]
    [InlineData("36", "AEROCARIBBEAN AIRLINES", EntityType.Entity)]
    [InlineData("7412", "HERMANN", EntityType.Vessel)]
    [InlineData("9214", "AL-QUDS ONE", EntityType.Aircraft)]
    [InlineData("6749", "NUÑEZ SANTANA, José Luis", EntityType.Individual)]
    [InlineData("16123", "O'BRIEN SHIPPING LTD", EntityType.Entity)]
    public void Maps_primary_name_and_entity_type(string id, string expectedName, EntityType expectedType)
    {
        var entity = ParseFixture().Entities.Single(e => e.ListEntryId == id);

        Assert.Equal(expectedName, entity.PrimaryName);
        Assert.Equal(expectedType, entity.Type);
    }

    [Fact]
    public void Extracts_aka_aliases_from_remarks_including_embedded_apostrophes()
    {
        var zawahiri = ParseFixture().Entities.Single(e => e.ListEntryId == "2676");

        Assert.Equal(
            new[] { "ABU MUHAMMAD", "ABU AL-MU'IZ", "THE DOCTOR", "AL ZAWAHIRI, Ayman" },
            zawahiri.Aliases);
    }

    [Fact]
    public void Leaves_aliases_empty_when_remarks_have_none()
    {
        var putin = ParseFixture().Entities.Single(e => e.ListEntryId == "11906");

        Assert.Empty(putin.Aliases);
    }

    [Fact]
    public void Returns_empty_list_for_empty_input()
    {
        using var stream = new MemoryStream();

        var list = new OfacCsvParser().Parse(stream, ListSource.OfacSdn);

        Assert.Empty(list.Entities);
        Assert.Equal(0, list.Report.TotalRows);
    }
}
