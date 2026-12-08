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

/// <summary>
/// The nested Wyscout "role" object describing a player's coarse position
/// </summary>
public class WyscoutRole
{
    /// <summary>
    /// Two-letter code: 'GK', 'DF', 'MD', 'FW'
    /// </summary>
    [JsonPropertyName("code2")]
    public string? Code2 { get; set; }

    /// <summary>
    /// Three-letter code: 'GKP', 'DEF', 'MID', 'FWD'
    /// </summary>
    [JsonPropertyName("code3")]
    public string? Code3 { get; set; }

    /// <summary>
    /// Name: 'Goalkeeper', 'Defender', 'Midfielder', 'Forward'
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

/// <summary>
/// One entry of players.json.
/// </summary>
public class WyscoutPlayerDto
{
    [JsonPropertyName("wyId")]
    public int WyId { get; set; }

    [JsonPropertyName("firstName")]
    public string? FirstName { get; set; }

    [JsonPropertyName("middleName")]
    public string? MiddleName { get; set; }

    [JsonPropertyName("lastName")]
    public string? LastName { get; set; }

    /// <summary>
    /// Abbreviated display name: "H. Tekin"
    /// </summary>
    [JsonPropertyName("shortName")]
    public string? ShortName { get; set; }

    /// <summary>
    /// ISO date: "1989-06-17".
    /// </summary>
    [JsonPropertyName("birthDate")]
    public string? BirthDate { get; set; }

    /// <summary>
    /// Preferred foot: 'left', 'right', 'both', or empty/'null' when unknown
    /// </summary>
    [JsonPropertyName("foot")]
    public string? Foot { get; set; }

    /// <summary>
    /// Height in centimetres
    /// 0 or missing when unknown
    /// </summary>
    [JsonPropertyName("height")]
    public int? Height { get; set; }

    /// <summary>
    /// Weight in kilograms
    /// 0 or missing when unknown
    /// </summary>
    [JsonPropertyName("weight")]
    public int? Weight { get; set; }

    [JsonPropertyName("role")]
    public WyscoutRole? Role { get; set; }

    /// <summary>
    /// Nationality by passport
    /// </summary>
    [JsonPropertyName("passportArea")]
    public WyscoutArea? PassportArea { get; set; }

    /// <summary>
    /// Wyscout id of the player's current club
    /// The dataset is inconsistent about this field -> use FlexibleNullableIntConverter to read it
    /// </summary>
    [JsonPropertyName("currentTeamId")]
    [JsonConverter(typeof(FlexibleNullableIntConverter))]
    public int? CurrentTeamId { get; set; }
}

/// <summary>
/// A nested Wyscout "teamsData" object inside a match.json
/// </summary>
public class WyscoutMatchTeam
{
    [JsonPropertyName("teamId")]
    public int TeamId { get; set; }

    /// <summary>
    /// 'home' or 'away'
    /// </summary>
    [JsonPropertyName("side")]
    public string? Side { get; set; }

    /// <summary>
    /// Full-time goals scored by this side
    /// </summary>
    [JsonPropertyName("score")]
    public int Score { get; set; }
}

/// <summary>
/// One entry of matches.json.
/// </summary>
public class WyscoutMatchDto
{
    [JsonPropertyName("wyId")]
    public int WyId { get; set; }

    [JsonPropertyName("competitionId")]
    public int CompetitionId { get; set; }

    /// <summary>
    /// Kick-off in UTC: "2018-05-13 14:00:00"
    /// </summary>
    [JsonPropertyName("dateutc")]
    public string? DateUtc { get; set; }

    [JsonPropertyName("gameweek")]
    public int? Gameweek { get; set; }

    /// <summary>
    /// Map keyed by stringified team id
    /// One home entry and one away entry
    /// </summary>
    [JsonPropertyName("teamsData")]
    public Dictionary<string, WyscoutMatchTeam>? TeamsData { get; set; }
}

/// <summary>
/// A single {x, y} coordinate in the Wyscout event positions array
/// </summary>
public class WyscoutPosition
{
    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }
}

/// <summary>
/// A single Wyscout event tag
/// </summary>
public class WyscoutTag
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}

/// <summary>
/// One entry of events.json
/// The scraper groups events by matchId and stores each match's events
/// under payload.events (entity_type "match_events")
/// </summary>
public class WyscoutEventDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("matchId")]
    public int MatchId { get; set; }

    [JsonPropertyName("playerId")]
    [JsonConverter(typeof(FlexibleNullableIntConverter))]
    public int? PlayerId { get; set; }

    [JsonPropertyName("teamId")]
    [JsonConverter(typeof(FlexibleNullableIntConverter))]
    public int? TeamId { get; set; }

    [JsonPropertyName("eventId")]
    public int EventId { get; set; }

    [JsonPropertyName("subEventId")]
    [JsonConverter(typeof(FlexibleNullableIntConverter))]
    public int? SubEventId { get; set; }

    /// <summary>
    /// Match period: '1H' or '2H'
    /// </summary>
    [JsonPropertyName("matchPeriod")]
    public string? MatchPeriod { get; set; }

    [JsonPropertyName("eventSec")]
    public float? EventSec { get; set; }

    /// <summary>
    /// Origin and (optionally) destination coordinates, each 0-100.
    /// </summary>
    [JsonPropertyName("positions")]
    public List<WyscoutPosition>? Positions { get; set; }

    [JsonPropertyName("tags")]
    public List<WyscoutTag>? Tags { get; set; }
}
