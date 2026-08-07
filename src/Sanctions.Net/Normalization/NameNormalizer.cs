using System.Globalization;
using System.Text;

namespace Sanctions.Net.Normalization;

/// <summary>Pure functions that fold names into a canonical comparable form.</summary>
public static class NameNormalizer
{
    private const char TokenSeparator = ' ';
    private const char HighSurrogateStart = '\uD800';
    private const char LowSurrogateEnd = '\uDFFF';
    private static readonly char[] Apostrophes = ['\'', '’', 'ʼ', '`'];

    /// <summary>Lowercases, folds diacritics, strips punctuation and collapses whitespace.</summary>
    public static string Normalize(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var decomposed = ScrubUnpairedSurrogates(name).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            var strippableCategory = category is UnicodeCategory.NonSpacingMark
                                             or UnicodeCategory.SpacingCombiningMark
                                             or UnicodeCategory.EnclosingMark
                                             or UnicodeCategory.Format
                                             or UnicodeCategory.Control;

            if ((!char.IsWhiteSpace(ch) && strippableCategory) || IsBmpDefaultIgnorable(ch))
            {
                continue;
            }

            if (Array.IndexOf(Apostrophes, ch) >= 0)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(ch);
            var folded = FoldSpecial(lower);

            if (folded is not null)
            {
                builder.Append(folded);
            }
            else
            {
                builder.Append(char.IsLetterOrDigit(lower) ? lower : TokenSeparator);
            }
        }

        var tokens = builder.ToString().Split(TokenSeparator, StringSplitOptions.RemoveEmptyEntries);

        return string.Join(TokenSeparator, tokens).Normalize(NormalizationForm.FormC);
    }

    /// <summary>Splits a name into its normalized tokens.</summary>
    public static string[] Tokenize(string name)
    {
        var normalized = Normalize(name);

        return normalized.Length == 0
            ? []
            : normalized.Split(TokenSeparator);
    }

    /// <summary>Normalizes and sorts tokens so word order stops mattering.</summary>
    public static string TokenSortKey(string name)
        => SortTokens(Tokenize(name));

    internal static string SortTokensOf(string normalized)
        => normalized.Length == 0
            ? string.Empty
            : SortTokens(normalized.Split(TokenSeparator));

    private static string SortTokens(string[] tokens)
    {
        Array.Sort(tokens, StringComparer.Ordinal);

        return string.Join(TokenSeparator, tokens);
    }

    private static string ScrubUnpairedSurrogates(string name)
    {
        if (name.AsSpan().IndexOfAnyInRange(HighSurrogateStart, LowSurrogateEnd) < 0)
        {
            return name;
        }

        var builder = new StringBuilder(name.Length);

        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];

            if (char.IsHighSurrogate(ch) && i + 1 < name.Length && char.IsLowSurrogate(name[i + 1]))
            {
                builder.Append(ch).Append(name[i + 1]);
                i++;
            }
            else if (char.IsSurrogate(ch))
            {
                builder.Append(TokenSeparator);
            }
            else
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    // BMP Default_Ignorable_Code_Point characters that render blank. Most are OtherLetter
    // (Hangul fillers) or unassigned/reserved, so the NonSpacingMark/Format/Control/mark skip
    // does not catch them; U+17B4..U+17B5 are NonSpacingMark and already covered, listed here
    // for a complete Default_Ignorable set. Left in place they embed an invisible glyph inside
    // a token and defeat exact matching. Astral-plane default-ignorables (tag characters,
    // variation-selector supplement) are the documented 0.2 codepoint-awareness item and are
    // intentionally not handled here.
    private static bool IsBmpDefaultIgnorable(char ch) => ch switch
    {
        >= (char)0x115F and <= (char)0x1160 => true,
        >= (char)0x17B4 and <= (char)0x17B5 => true,
        (char)0x2065 => true,
        (char)0x3164 => true,
        (char)0xFFA0 => true,
        >= (char)0xFFF0 and <= (char)0xFFF8 => true,
        _ => false,
    };

    private static string? FoldSpecial(char lower) => lower switch
    {
        'ı' => "i",
        'ß' => "ss",
        'æ' => "ae",
        'œ' => "oe",
        'ø' => "o",
        'đ' => "d",
        'ł' => "l",
        'ð' => "d",
        'þ' => "th",
        _ => null,
    };
}
