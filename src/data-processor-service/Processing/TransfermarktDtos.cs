using System.Text.Json.Serialization;

namespace DataProcessor.Processing;

/// DTOs that mirror the raw Transfermarkt player record stored in MongoDB
/// Only the fields that are used in the ETL are declared
/// The worker reads the wrapped payload.items into these DTOs

/// <summary>
/// One entry of transfermarkt player record
/// </summary>
public class TransfermarktPlayerDto
{
    [JsonPropertyName("tm_player_id")]
    public string? TmPlayerId { get; set; }

    [JsonPropertyName("player_name")]
    public string? PlayerName { get; set; }

    [JsonPropertyName("profile")]
    public TmProfile? Profile { get; set; }

    [JsonPropertyName("market_value_history")]
    public List<TmMarketValueEntry>? MarketValueHistory { get; set; }

    [JsonPropertyName("transfers")]
    public List<TmTransferEntry>? Transfers { get; set; }

    [JsonPropertyName("injuries")]
    public List<TmInjuryEntry>? Injuries { get; set; }
}

/// <summary>
/// A nested "profile" object of a Transfermarkt player record
/// </summary>
public class TmProfile
{
    [JsonPropertyName("dateOfBirth")]
    public string? DateOfBirth { get; set; }

    [JsonPropertyName("height")]
    public int? Height { get; set; }

    [JsonPropertyName("foot")]
    public string? Foot { get; set; }

    [JsonPropertyName("citizenship")]
    public List<string>? Citizenship { get; set; }
}

/// <summary>
/// One entry of a Transfermarkt market value
/// </summary>
public class TmMarketValueEntry
{
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    [JsonPropertyName("marketValue")]
    public decimal? MarketValue { get; set; }

    [JsonPropertyName("clubName")]
    public string? ClubName { get; set; }
}

/// <summary>
/// A nested "club" object of a Transfermarkt transfer record
/// </summary>
public class TmClub
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

/// <summary>
/// One entry of a Transfermarkt transfer record
/// </summary>
public class TmTransferEntry
{
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    [JsonPropertyName("clubFrom")]
    public TmClub? ClubFrom { get; set; }

    [JsonPropertyName("clubTo")]
    public TmClub? ClubTo { get; set; }

    [JsonPropertyName("fee")]
    public decimal? Fee { get; set; }

    [JsonPropertyName("transferType")]
    public string? TransferType { get; set; }
}

/// <summary>
/// One entry of a Transfermarkt injury record
/// </summary>
public class TmInjuryEntry
{
    [JsonPropertyName("injury")]
    public string? Injury { get; set; }

    [JsonPropertyName("fromDate")]
    public string? FromDate { get; set; }

    [JsonPropertyName("untilDate")]
    public string? UntilDate { get; set; }

    [JsonPropertyName("days")]
    public int? Days { get; set; }

    [JsonPropertyName("gamesMissed")]
    public int? GamesMissed { get; set; }
}