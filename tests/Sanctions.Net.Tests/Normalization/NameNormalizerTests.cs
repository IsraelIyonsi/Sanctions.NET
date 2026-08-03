using Sanctions.Net.Normalization;

namespace Sanctions.Net.Tests.Normalization;

public class NameNormalizerTests
{
    [Theory]
    [InlineData("Ayman al-Zawahiri", "ayman al zawahiri")]
    [InlineData("AYMAN AL-ZAWAHIRI", "ayman al zawahiri")]
    [InlineData("Núñez", "nunez")]
    [InlineData("NÚÑEZ, José", "nunez jose")]
    [InlineData("Müller", "muller")]
    [InlineData("Çelik", "celik")]
    [InlineData("Đorđević", "dordevic")]
    [InlineData("Łukasz", "lukasz")]
    [InlineData("Sørensen", "sorensen")]
    [InlineData("Straße", "strasse")]
    [InlineData("Ægir", "aegir")]
    [InlineData("O'Brien", "obrien")]
    [InlineData("O’Brien", "obrien")]
    [InlineData("ABU AL-MU'IZ", "abu al muiz")]
    [InlineData("ZAWAHIRI, Ayman", "zawahiri ayman")]
    [InlineData("  Vladimir   PUTIN  ", "vladimir putin")]
    [InlineData("Kim\tJong-un", "kim jong un")]
    [InlineData("J. P. Morgan & Co.", "j p morgan co")]
    [InlineData("putin", "putin")]
    [InlineData("X", "x")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("---", "")]
    [InlineData("Adanalı", "adanali")]
    [InlineData("Kadıoğlu", "kadioglu")]
    [InlineData("İstanbul", "istanbul")]
    [InlineData("أيمن الظواهري", "ايمن الظواهري")]
    [InlineData("مُحَمَّد", "محمد")]
    [InlineData("Ким Чен Ын", "ким чен ын")]
    [InlineData("金正恩", "金正恩")]
    public void Normalize_folds_case_diacritics_punctuation_and_whitespace(string input, string expected)
        => Assert.Equal(expected, NameNormalizer.Normalize(input));

    [Theory]
    [InlineData("Ayman \uD800 Zawahiri", "ayman zawahiri")]
    [InlineData("\uDC00Nunez", "nunez")]
    [InlineData("Zawahiri\uD800", "zawahiri")]
    [InlineData("\uD800", "")]
    [InlineData("John😀Smith", "john smith")]
    public void Normalize_drops_unpaired_surrogates_and_astral_symbols_without_throwing(string input, string expected)
        => Assert.Equal(expected, NameNormalizer.Normalize(input));

    [Fact]
    public void Normalize_handles_very_long_names()
    {
        var input = string.Join(" ", Enumerable.Repeat("Wolfeschlegelsteinhausenbergerdorff", 40));
        var normalized = NameNormalizer.Normalize(input);

        Assert.Equal(string.Join(" ", Enumerable.Repeat("wolfeschlegelsteinhausenbergerdorff", 40)), normalized);
    }

    [Theory]
    [InlineData("Ayman al-Zawahiri", "al ayman zawahiri")]
    [InlineData("AL-ZAWAHIRI AYMAN", "al ayman zawahiri")]
    [InlineData("ZAWAHIRI, Ayman al-", "al ayman zawahiri")]
    [InlineData("Putin Vladimir", "putin vladimir")]
    [InlineData("Vladimir Putin", "putin vladimir")]
    [InlineData("putin", "putin")]
    [InlineData("", "")]
    public void TokenSortKey_orders_tokens_deterministically(string input, string expected)
        => Assert.Equal(expected, NameNormalizer.TokenSortKey(input));

    [Theory]
    [InlineData("Ayman al-Zawahiri", new[] { "ayman", "al", "zawahiri" })]
    [InlineData("single", new[] { "single" })]
    [InlineData("", new string[0])]
    public void Tokenize_splits_normalized_names(string input, string[] expected)
        => Assert.Equal(expected, NameNormalizer.Tokenize(input));
}
