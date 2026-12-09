using System.Globalization;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Shared date helpers for the Transfermarkt facts
/// </summary>
public static class TransfermarktDates
{
    /// <summary>
    /// End of the analysed 2017/18 season
    /// Market-value and transfer entries dated after this, and injuries starting after this, are excluded
    /// </summary>
    public static readonly DateOnly SeasonCutoff = new(2018, 6, 30);

    public static DateOnly? ParseDate(string? iso) =>
        DateOnly.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : null;

    public static bool WithinSeason(DateOnly? date) =>
        date is { } d && d <= SeasonCutoff;
}