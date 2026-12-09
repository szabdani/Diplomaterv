namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Shared text-hygiene helpers for the Capology records
/// </summary>
public static class CapologyText
{
    /// <summary>
    /// Maps Capology's "2017-2018" season string to the warehouse label
    /// </summary>
    internal static string NormaliseSeasonLabel(string? season) =>
        string.IsNullOrWhiteSpace(season) ? "2017-2018" : season.Trim();
}