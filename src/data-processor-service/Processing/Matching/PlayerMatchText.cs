using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DataProcessor.Processing.Matching;

/// <summary>
/// Text and date helpers for matching external player IDs to dwh player id
/// </summary>
public class PlayerMatchText
{
    public int PlayerId { get; }
    public string Method { get; }
    public double Confidence { get; }

    public PlayerMatchText(int playerId, string method, double confidence)
    {
        PlayerId = playerId;
        Method = method;
        Confidence = confidence;
    }

    private static readonly Regex UnicodeEscape = new(@"\\u([0-9a-fA-F]{4})", RegexOptions.Compiled);
    private static readonly Regex NonAlphanumeric = new(@"[^a-z0-9\s]", RegexOptions.Compiled);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    /// <summary>
    /// Strips accents and lowercases text for reliable token comparison
    /// </summary>
    internal static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var decoded = UnicodeEscape.Replace(text, m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());

        var decomposed = decoded.Normalize(NormalizationForm.FormKD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }

        var cleaned = NonAlphanumeric.Replace(sb.ToString().ToLowerInvariant(), " ");
        return Whitespace.Replace(cleaned, " ").Trim();
    }

    /// <summary>
    /// Significant tokens (length >= MinTokenLength) of a normalized string
    /// </summary>
    internal static HashSet<string> Tokenize(string normalized, int MinTokenLength = 3) =>  
        normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= MinTokenLength)
            .ToHashSet();

    /// <summary>
    /// Attempts to create a DateOnly from the given year, month, and day
    /// </summary>
    private static bool TryMakeDate(int year, int month, int day, out DateOnly date)
    {
        if (month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month))
        {
            date = new DateOnly(year, month, day);
            return true;
        }
        date = default;
        return false;
    }

    /// <summary>
    /// The date itself plus, when day and month are both plausibly swapped
    /// </summary>
    internal static IEnumerable<DateOnly> DobVariants(DateOnly? dob)
    {
        if (dob is not { } d)
            yield break;

        yield return d;

        if (d.Day is >= 1 and <= 12 && d.Month != d.Day)
        {
            // Swap day and month if the swap forms a valid date.
            if (TryMakeDate(d.Year, d.Day, d.Month, out var swapped))
                yield return swapped;
        }
    }

    /// <summary>
    /// Longest common subsequence length of two strings
    /// </summary>
    private static int LongestCommonSubsequence(string a, string b)
    {
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                cur[j] = a[i - 1] == b[j - 1]
                    ? prev[j - 1] + 1
                    : Math.Max(prev[j], cur[j - 1]);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }

    /// <summary>
    /// Normalized similarity in [0,1] based on the longest common subsequence length
    /// </summary>
    internal static double Similarity(string a, string b)
    {
        if (a.Length == 0 && b.Length == 0)
            return 1.0;
        if (a.Length == 0 || b.Length == 0)
            return 0.0;

        int lcs = LongestCommonSubsequence(a, b);
        return 2.0 * lcs / (a.Length + b.Length);
    }
}