using Sanctions.Net.Parsing;

namespace Sanctions.Net.Tests.Parsing;

public class CsvReaderTests
{
    private static List<string[]> Read(string csv)
        => CsvReader.ReadRecords(new StringReader(csv)).ToList();

    [Fact]
    public void Reads_simple_unquoted_records()
    {
        var records = Read("a,b,c\n1,2,3");

        Assert.Equal(2, records.Count);
        Assert.Equal(new[] { "a", "b", "c" }, records[0]);
        Assert.Equal(new[] { "1", "2", "3" }, records[1]);
    }

    [Fact]
    public void Reads_quoted_fields_containing_commas()
    {
        var records = Read("36,\"ZAWAHIRI, Ayman\",\"individual\"");

        Assert.Single(records);
        Assert.Equal(new[] { "36", "ZAWAHIRI, Ayman", "individual" }, records[0]);
    }

    [Fact]
    public void Reads_escaped_double_quotes_inside_quoted_fields()
    {
        var records = Read("1,\"the \"\"Doctor\"\"\",x");

        Assert.Equal(new[] { "1", "the \"Doctor\"", "x" }, records[0]);
    }

    [Fact]
    public void Reads_newlines_inside_quoted_fields()
    {
        var records = Read("1,\"line one\nline two\",3");

        Assert.Single(records);
        Assert.Equal("line one\nline two", records[0][1]);
    }

    [Fact]
    public void Handles_crlf_line_endings()
    {
        var records = Read("a,b\r\nc,d\r\n");

        Assert.Equal(2, records.Count);
        Assert.Equal(new[] { "a", "b" }, records[0]);
        Assert.Equal(new[] { "c", "d" }, records[1]);
    }

    [Fact]
    public void Skips_blank_lines()
    {
        var records = Read("a,b\n\n\nc,d\n");

        Assert.Equal(2, records.Count);
    }

    [Theory]
    [InlineData("a,,c", new[] { "a", "", "c" })]
    [InlineData(",b,", new[] { "", "b", "" })]
    [InlineData("\"\",b", new[] { "", "b" })]
    public void Preserves_empty_fields(string csv, string[] expected)
        => Assert.Equal(expected, Read(csv)[0]);

    [Fact]
    public void Handles_unterminated_quote_at_end_of_input()
    {
        var records = Read("1,\"unterminated");

        Assert.Single(records);
        Assert.Equal("unterminated", records[0][1]);
    }

    [Fact]
    public void Returns_no_records_for_empty_input()
        => Assert.Empty(Read(""));

    [Fact]
    public void Treats_quotes_followed_by_trailing_text_leniently()
    {
        var records = Read("1,\"quoted\" trailing,3");

        Assert.Equal(3, records[0].Length);
        Assert.StartsWith("quoted", records[0][1]);
    }
}
