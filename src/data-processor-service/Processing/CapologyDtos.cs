using System.Text.Json.Serialization;

namespace DataProcessor.Processing;

/// DTOs that mirror the raw Capology JSON stored in MongoDB
/// Only the fields that are used in the ETL are declared
/// The worker reads the wrapped payload.items into these DTOs

/// <summary>
/// One entry of a "club".json
/// </summary>
public class CapologyClubDto
{
    /// <summary>
    /// Capology club slug: "arsenal", "manchester-city", "psg"
    /// </summary>
    [JsonPropertyName("club")]
    public string? Club { get; set; }

    /// <summary>
    /// League display name: "Premier League".
    /// </summary>
    [JsonPropertyName("league")]
    public string? League { get; set; }

    /// <summary>
    /// Season label: "2017-2018".
    /// </summary>
    [JsonPropertyName("season")]
    public string? Season { get; set; }

    [JsonPropertyName("salaries")]
    public List<CapologySalaryDto>? Salaries { get; set; }
}

/// <summary>
/// One entry of a squad player's wage row inside a club payload
/// </summary>
public class CapologySalaryDto
{
    /// <summary>
    /// Player display name as shown on Capology: "Mesut Özil"
    /// </summary>
    [JsonPropertyName("player")]
    public string? Player { get; set; }

    /// <summary>
    /// Weekly wage as scraped text: "£ 350,000", "€ 264,231", 
    /// Or "-" when Capology reports no figure
    /// </summary>
    [JsonPropertyName("weekly_wage")]
    public string? WeeklyWage { get; set; }

    /// <summary>
    /// Annual wage as scraped text: "£ 18,200,000", "€ 13,740,012", 
    /// Or "-" when Capology reports no figure
    /// </summary>
    [JsonPropertyName("annual_wage")]
    public string? AnnualWage { get; set; }
}