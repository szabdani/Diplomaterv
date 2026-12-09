using System.Globalization;
using System.Text.RegularExpressions;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// A parsed wage: the amount in euros and the currency it was reported in
/// </summary>
public readonly record struct ParsedWage(decimal? AmountEur, string SourceCurrency);

/// <summary>
/// Parses Capology's scraped wage strings and converts them to a single euro amount
/// Stores the source currency as well
/// </summary>
public static class WageParser
{
    /// <summary>
    /// 2017 average reference rate used to convert pound wages to euros so all
    /// salaries are comparable in a single currency (1 GBP ≈ 1.14 EUR)
    /// </summary>
    public const decimal GbpToEur = 1.14m;

    public const string CurrencyEur = "EUR";
    public const string CurrencyGbp = "GBP";

    // Keeps only digits, drops the currency symbol, spaces and thousands commas
    private static readonly Regex Digits = new(@"[^0-9]", RegexOptions.Compiled);

    /// <summary>
    /// Parses one wage string
    /// Returns a null amount for missing/"-"/unparseable values
    /// </summary>
    public static ParsedWage Parse(string? raw)
    {
        string currency = DetectCurrency(raw);

        if (string.IsNullOrWhiteSpace(raw))
            return new ParsedWage(null, currency);

        var trimmed = raw.Trim();
        // Capology uses "-" (and occasionally "–") for "no reported wage"
        if (trimmed is "-" or "–" or "—")
            return new ParsedWage(null, currency);

        var digits = Digits.Replace(trimmed, "");
        if (digits.Length == 0 || !decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
            return new ParsedWage(null, currency);

        if (currency == CurrencyGbp)
            amount = Math.Round(amount * GbpToEur, 0, MidpointRounding.AwayFromZero);

        return new ParsedWage(amount, currency);
    }

    /// <summary>
    /// Determines the source currency from the symbol in the string
    /// </summary>
    public static string DetectCurrency(string? raw)
    {
        if (!string.IsNullOrEmpty(raw) && raw.Contains('£'))
            return CurrencyGbp;
        return CurrencyEur;
    }
}