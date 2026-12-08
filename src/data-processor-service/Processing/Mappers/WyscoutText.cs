using System.Text.RegularExpressions;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Shared text-hygiene helpers for the Wyscout payloads
/// </summary>
public static class WyscoutText
{
    /// <summary>
    /// Matches a literal "\uXXXX" escape sequence (a real backslash, not a control char).
    /// </summary>
    private static readonly Regex LiteralUnicodeEscape = new(@"\\u(?<hex>[0-9A-Fa-f]{4})", RegexOptions.Compiled);

    /// <summary>
    /// The public Wyscout dataset stores accented names with a literal "\uXXXX" escape text
    /// The scraper keeps the format, so this function decodes those escapes back into real Unicode characters
    ///
    /// Returns null/empty inputs unchanged so callers keep control over null vs empty-string semantics
    /// </summary>
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(value))]
    internal static string? DecodeWyscoutEscapes(string? value)
    {
        if (string.IsNullOrEmpty(value) || !value.Contains("\\u"))
            return value;

        return LiteralUnicodeEscape.Replace(
            value,
            m => ((char)Convert.ToInt32(m.Groups["hex"].Value, 16)).ToString());
    }
}
