using System.Text.Json.Serialization;

namespace DataProcessor.Processing;

/// <summary>
/// DTOs that mirror the raw Wyscout JSON stored in MongoDB
/// Only the fields that are used in the ETL are declared
/// The worker reads the wrapped payload.items into these DTOs
/// </summary>
public class WyscoutDtos
{
    [JsonPropertyName("items")]
    public List<WyscoutCompetitionDto>? Competitions { get; set; }

    [JsonPropertyName("teams")]
    public List<WyscoutTeamDto>? Teams { get; set; }
}

/// <summary>
/// A nested Wyscout "area" object (country), present on both competitions and teams
/// </summary>
public class WyscoutArea
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("alpha3code")]
    public string? Alpha3Code { get; set; }
}

/// <summary>
/// One entry of competitions.json
/// </summary>
public class WyscoutCompetitionDto
{
    [JsonPropertyName("wyId")]
    public int WyId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("area")]
    public WyscoutArea? Area { get; set; }

    /// <summary>
    /// 'club' for domestic leagues
    /// 'national' for international tournaments
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

/// <summary>
/// One entry of teams.json
/// </summary>
public class WyscoutTeamDto
{
    [JsonPropertyName("wyId")]
    public int WyId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("officialName")]
    public string? OfficialName { get; set; }

    [JsonPropertyName("area")]
    public WyscoutArea? Area { get; set; }

    /// <summary>
    /// 'club' for domestic leagues
    /// 'national' for international tournaments
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }
}
