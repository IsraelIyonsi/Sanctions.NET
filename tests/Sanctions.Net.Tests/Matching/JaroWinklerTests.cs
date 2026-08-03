using Sanctions.Net.Matching;

namespace Sanctions.Net.Tests.Matching;

public class JaroWinklerTests
{
    [Theory]
    [InlineData("martha", "marhta", 0.961)]
    [InlineData("dixon", "dicksonx", 0.813)]
    [InlineData("dwayne", "duane", 0.840)]
    [InlineData("jellyfish", "smellyfish", 0.896)]
    [InlineData("hello", "hello", 1.000)]
    [InlineData("abc", "xyz", 0.000)]
    public void Similarity_matches_published_reference_values(string a, string b, double expected)
        => Assert.Equal(expected, JaroWinkler.Similarity(a, b), 3);

    [Theory]
    [InlineData("", "", 1.0)]
    [InlineData("", "abc", 0.0)]
    [InlineData("abc", "", 0.0)]
    [InlineData("a", "a", 1.0)]
    [InlineData("a", "b", 0.0)]
    public void Similarity_handles_empty_and_single_char_inputs(string a, string b, double expected)
        => Assert.Equal(expected, JaroWinkler.Similarity(a, b), 3);

    [Fact]
    public void Similarity_is_symmetric()
    {
        Assert.Equal(JaroWinkler.Similarity("zawahiri", "zawahiry"), JaroWinkler.Similarity("zawahiry", "zawahiri"), 10);
    }

    [Fact]
    public void Similarity_is_bounded_between_zero_and_one()
    {
        var pairs = new[] { ("abcdef", "fedcba"), ("aaa", "aaaaaaaaaa"), ("zz", "zzzzz"), ("q", "qqqqqqqq") };

        foreach (var (a, b) in pairs)
        {
            var score = JaroWinkler.Similarity(a, b);
            Assert.InRange(score, 0.0, 1.0);
        }
    }

    [Fact]
    public void Similarity_rewards_common_prefix()
    {
        var withPrefix = JaroWinkler.Similarity("zawahiri", "zawahiry");
        var withoutPrefix = JaroWinkler.Similarity("iriwahaz", "yriwahaz");

        Assert.True(withPrefix > withoutPrefix);
    }
}
