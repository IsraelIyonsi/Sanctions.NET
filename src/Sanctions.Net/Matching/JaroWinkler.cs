namespace Sanctions.Net.Matching;

/// <summary>Jaro-Winkler string similarity, returned in the range 0..1.</summary>
public static class JaroWinkler
{
    private const double WinklerPrefixScale = 0.1;
    private const int WinklerMaxPrefixLength = 4;
    private const double IdenticalScore = 1.0;
    private const double NoSimilarity = 0.0;

    /// <summary>Computes the Jaro-Winkler similarity of two strings.</summary>
    public static double Similarity(string first, string second)
    {
        if (first.Length == 0 && second.Length == 0)
        {
            return IdenticalScore;
        }

        if (first.Length == 0 || second.Length == 0)
        {
            return NoSimilarity;
        }

        if (string.Equals(first, second, StringComparison.Ordinal))
        {
            return IdenticalScore;
        }

        var jaro = Jaro(first, second);

        if (jaro == NoSimilarity)
        {
            return NoSimilarity;
        }

        var prefixLength = CommonPrefixLength(first, second);

        return jaro + prefixLength * WinklerPrefixScale * (IdenticalScore - jaro);
    }

    private static double Jaro(string first, string second)
    {
        var matchWindow = Math.Max(0, Math.Max(first.Length, second.Length) / 2 - 1);
        var firstMatched = new bool[first.Length];
        var secondMatched = new bool[second.Length];
        var matches = 0;

        for (var i = 0; i < first.Length; i++)
        {
            var start = Math.Max(0, i - matchWindow);
            var end = Math.Min(i + matchWindow + 1, second.Length);

            for (var j = start; j < end; j++)
            {
                if (secondMatched[j] || first[i] != second[j])
                {
                    continue;
                }

                firstMatched[i] = true;
                secondMatched[j] = true;
                matches++;
                break;
            }
        }

        if (matches == 0)
        {
            return NoSimilarity;
        }

        var transpositions = 0;
        var k = 0;

        for (var i = 0; i < first.Length; i++)
        {
            if (!firstMatched[i])
            {
                continue;
            }

            while (!secondMatched[k])
            {
                k++;
            }

            if (first[i] != second[k])
            {
                transpositions++;
            }

            k++;
        }

        double m = matches;

        return (m / first.Length + m / second.Length + (m - transpositions / 2.0) / m) / 3.0;
    }

    private static int CommonPrefixLength(string first, string second)
    {
        var max = Math.Min(WinklerMaxPrefixLength, Math.Min(first.Length, second.Length));
        var length = 0;

        while (length < max && first[length] == second[length])
        {
            length++;
        }

        return length;
    }
}
