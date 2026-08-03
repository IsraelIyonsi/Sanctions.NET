using Sanctions.Net.Parsing;

namespace Sanctions.Net.Tests.Parsing;

public class OfacAltCsvParserTests
{
    private static OfacAltParseResult ParseFixture()
    {
        using var stream = TestFixtures.OpenRead(TestFixtures.OfacAltSample);

        return new OfacAltCsvParser().Parse(stream);
    }

    [Fact]
    public void Parses_alias_rows_grouped_by_entity_number_and_skips_malformed_ones()
    {
        var result = ParseFixture();

        Assert.Equal(5, result.AliasesByEntityNumber.Count);
        Assert.Equal(7, result.ParsedCount);
        Assert.Equal(3, result.SkippedCount);
    }

    [Theory]
    [InlineData("36", new[] { "AERO-CARIBBEAN", "EMPRESA AEROCARIBBEAN" })]
    [InlineData("173", new[] { "ANGLO CARIBBEAN COMPANY" })]
    [InlineData("2676", new[] { "THE DOCTOR", "ABDEL MUAZ" })]
    [InlineData("99999", new[] { "GHOST ENTRY" })]
    public void Groups_alias_names_under_their_entity_number(string entityNumber, string[] expected)
        => Assert.Equal(expected, ParseFixture().AliasesByEntityNumber[entityNumber]);

    [Fact]
    public void Returns_empty_result_for_empty_input()
    {
        using var stream = new MemoryStream();

        var result = new OfacAltCsvParser().Parse(stream);

        Assert.Empty(result.AliasesByEntityNumber);
        Assert.Equal(0, result.SkippedCount);
    }
}
