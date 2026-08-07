using Sanctions.Net.Matching;
using Sanctions.Net.Normalization;

namespace Sanctions.Net.Tests.Normalization;

public class InvisibleCharacterNormalizationTests
{
    public static TheoryData<string, char> InvisibleCharacters => new()
    {
        { "U+200B ZERO WIDTH SPACE", (char)0x200B },
        { "U+200C ZERO WIDTH NON-JOINER", (char)0x200C },
        { "U+200D ZERO WIDTH JOINER", (char)0x200D },
        { "U+FEFF ZERO WIDTH NO-BREAK SPACE (BOM)", (char)0xFEFF },
        { "U+00AD SOFT HYPHEN", (char)0x00AD },
        { "U+2060 WORD JOINER", (char)0x2060 },
        { "U+200E LEFT-TO-RIGHT MARK", (char)0x200E },
        { "U+200F RIGHT-TO-LEFT MARK", (char)0x200F },
        { "U+202A LEFT-TO-RIGHT EMBEDDING", (char)0x202A },
        { "U+202B RIGHT-TO-LEFT EMBEDDING", (char)0x202B },
        { "U+202C POP DIRECTIONAL FORMATTING", (char)0x202C },
        { "U+202D LEFT-TO-RIGHT OVERRIDE", (char)0x202D },
        { "U+202E RIGHT-TO-LEFT OVERRIDE", (char)0x202E },
        { "U+0000 NULL", (char)0x0000 },
        { "U+0080 C1 CONTROL", (char)0x0080 },
        { "U+115F HANGUL CHOSEONG FILLER", (char)0x115F },
        { "U+1160 HANGUL JUNGSEONG FILLER", (char)0x1160 },
        { "U+3164 HANGUL FILLER", (char)0x3164 },
        { "U+FFA0 HALFWIDTH HANGUL FILLER", (char)0xFFA0 },
        { "U+2065 RESERVED DEFAULT-IGNORABLE", (char)0x2065 },
    };

    private const char ZeroWidthSpace = (char)0x200B;
    private const char SpacingCombiningMark = (char)0x0903;
    private const char EnclosingMark = (char)0x20DD;

    [Theory]
    [MemberData(nameof(InvisibleCharacters))]
    public void Normalize_strips_invisible_format_and_control_characters(string _, char injected)
    {
        Assert.Equal("vladimir", NameNormalizer.Normalize("Vladi" + injected + "mir"));
        Assert.Equal("hermann", NameNormalizer.Normalize("HER" + injected + "MANN"));
        Assert.Equal("ayman al zawahiri", NameNormalizer.Normalize("Ayman al-Zawahi" + injected + "ri"));
    }

    [Theory]
    [MemberData(nameof(InvisibleCharacters))]
    public void Poisoned_single_token_scores_full_against_its_clean_counterpart(string _, char injected)
    {
        var poisoned = NormalizedName.Create("HER" + injected + "MANN");
        var clean = NormalizedName.Create("HERMANN");

        Assert.Equal(ScreeningDefaults.MaxScore, new ExactNormalizedMatcher().Score(poisoned, clean));
        Assert.Equal(ScreeningDefaults.MaxScore, new TokenSortMatcher().Score(poisoned, clean));
        Assert.Equal(ScreeningDefaults.MaxScore, new JaroWinklerMatcher().Score(poisoned, clean));
    }

    [Theory]
    [MemberData(nameof(InvisibleCharacters))]
    public void Poisoned_multi_token_scores_full_against_its_clean_counterpart(string _, char injected)
    {
        var poisoned = NormalizedName.Create("Vladi" + injected + "mir Putin");
        var clean = NormalizedName.Create("Vladimir Putin");

        Assert.Equal(ScreeningDefaults.MaxScore, new ExactNormalizedMatcher().Score(poisoned, clean));
        Assert.Equal(ScreeningDefaults.MaxScore, new TokenSortMatcher().Score(poisoned, clean));
        Assert.Equal(ScreeningDefaults.MaxScore, new JaroWinklerMatcher().Score(poisoned, clean));
    }

    [Fact]
    public void Normalize_strips_spacing_and_enclosing_combining_marks()
    {
        Assert.Equal("ab", NameNormalizer.Normalize("a" + SpacingCombiningMark + "b"));
        Assert.Equal("ab", NameNormalizer.Normalize("a" + EnclosingMark + "b"));
    }

    [Fact]
    public void Invisible_injection_is_defeated_under_exact_after_normalization_threshold()
    {
        var matchers = new INameMatcher[] { new ExactNormalizedMatcher(), new TokenSortMatcher() };
        var poisoned = NormalizedName.Create("Vladi" + ZeroWidthSpace + "mir");
        var clean = NormalizedName.Create("Vladimir");

        var best = matchers.Max(matcher => matcher.Score(poisoned, clean));

        Assert.Equal(ScreeningDefaults.MaxScore, best);
    }
}
