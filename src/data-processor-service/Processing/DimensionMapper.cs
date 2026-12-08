using DataProcessor.Model;
using System.Text.RegularExpressions;

namespace DataProcessor.Processing;

/// <summary>
/// Pure mapping functions from raw Wyscout DTOs to warehouse dimension entities
/// These can be unit-tested in isolation, without any database or I/O
/// </summary>
public static class DimensionMapper
{
    // =====================================================================
    // Field mapping helpers
    // =====================================================================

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

    // =====================================================================
    // dim_competition
    // =====================================================================

    /// <summary>
    /// Wyscout 'type' value for club (domestic) entities
    /// International (national) competitions are dropped
    /// </summary>
    public const string ClubType = "club";

    /// <summary>
    /// Returns true if a competition is in scope for the warehouse (domestic leagues only)
    /// </summary>
    public static bool IsInScope(WyscoutCompetitionDto competition) =>
        string.Equals(competition.Type, ClubType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Maps a raw Wyscout competition to a dim_competition entity
    /// </summary>
    public static DimCompetition ToDimCompetition(WyscoutCompetitionDto dto) => new()
    {
        WyCompetitionId = dto.WyId,
        Name = DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        Country = DecodeWyscoutEscapes(dto.Area?.Name) ?? string.Empty,
    };

    // =====================================================================
    // dim_team
    // =====================================================================

    /// <summary>
    /// Returns true if a team is in scope for the warehouse (domestic clubs only)
    /// </summary>
    public static bool IsInScope(WyscoutTeamDto team) =>
        string.Equals(team.Type, ClubType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Maps a raw Wyscout team to a dim_team entity
    /// </summary>
    public static DimTeam ToDimTeam(WyscoutTeamDto dto) => new()
    {
        WyTeamId = dto.WyId,
        OfficialName = DecodeWyscoutEscapes(dto.OfficialName) ?? DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        ShortName = DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        CompetitionId = null, // the ETL resolves this later by looking up the competition from match data
    };

    // =====================================================================
    // dim_position
    // =====================================================================

    /// <summary>
    /// Builds the full_name from the Wyscout first/middle/last name parts 
    /// Falls back to the decoded shortName, then to an empty string, so the NOT NULL full_name column is always satisfied
    /// </summary>
    internal static string ComposeFullName(WyscoutPlayerDto dto)
    {
        var parts = new[] { dto.FirstName, dto.MiddleName, dto.LastName }
            .Select(DecodeWyscoutEscapes)
            .Where(p => !string.IsNullOrWhiteSpace(p));

        var full = string.Join(' ', parts).Trim();
        if (!string.IsNullOrEmpty(full))
            return full;

        return DecodeWyscoutEscapes(dto.ShortName) ?? string.Empty;
    }

    /// <summary>
    /// Normalises the Wyscout foot value
    /// The dataset uses 'left', 'right', 'both', and empty string or "null" for unknown
    /// </summary>
    internal static string? NormaliseFoot(string? foot)
    {
        if (string.IsNullOrWhiteSpace(foot))
            return null;

        return foot.Equals("null", StringComparison.OrdinalIgnoreCase) ? null : foot;
    }

    /// <summary>
    /// Parses the Wyscout birthDate ("yyyy-MM-dd")
    /// Returns null when the value is absent or unparseable
    /// </summary>
    internal static DateOnly? ParseBirthDate(string? birthDate) =>
        DateOnly.TryParse(birthDate, out var date) ? date : null;

    /// <summary>
    /// Maps a Wyscout role to a dim_position entity
    /// </summary>
    public static DimPosition? ToDimPosition(WyscoutRole? role)
    {
        if (role is null || string.IsNullOrWhiteSpace(role.Code2))
            return null;

        return new DimPosition
        {
            WyPositionCode = role.Code2,
            WyPositionName = role.Name,
            PositionGroup = role.Name, // coarse group until Transfermarkt detail arrives
        };
    }

    // =====================================================================
    // dim_player
    // =====================================================================

    /// <summary>
    /// Maps a raw Wyscout player to a dim_player entity
    /// position_id, current_team_id, tm_player_id, and cap_matched are left null here. They are updated after the entity is created
    /// </summary>
    public static DimPlayer ToDimPlayer(WyscoutPlayerDto dto) => new()
    {
        WyPlayerId = dto.WyId,
        FullName = ComposeFullName(dto),
        ShortName = DecodeWyscoutEscapes(dto.ShortName),
        DateOfBirth = ParseBirthDate(dto.BirthDate),
        Nationality = DecodeWyscoutEscapes(dto.PassportArea?.Name),
        Foot = NormaliseFoot(dto.Foot),
        HeightCm = dto.Height is > 0 ? dto.Height : null,
        WeightKg = dto.Weight is > 0 ? dto.Weight : null,
        PositionId = null,
        CurrentTeamId = null,
        CapMatched = false,
    };

    // =====================================================================
    // dim_match
    // =====================================================================

    /// <summary>
    /// Parses the Wyscout dateutc ("yyyy-MM-dd HH:mm:ss") into the match date
    /// Only the calendar date is kept
    /// </summary>
    internal static DateOnly? ParseMatchDate(string? dateUtc)
    {
        if (string.IsNullOrWhiteSpace(dateUtc))
            return null;

        return DateTime.TryParse(dateUtc, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var dt)
            ? DateOnly.FromDateTime(dt)
            : null;
    }

    /// <summary>
    /// Returns the Wyscout team id for the given side ('home' or 'away')
    /// </summary>
    internal static int? WyTeamIdForSide(WyscoutMatchDto dto, string side) =>
        dto.TeamsData?.Values
            .FirstOrDefault(t => string.Equals(t.Side, side, StringComparison.OrdinalIgnoreCase))
            ?.TeamId;

    /// <summary>
    /// Returns the full-time score for the given side ('home' or 'away')
    /// </summary>
    internal static short? ScoreForSide(WyscoutMatchDto dto, string side)
    {
        var team = dto.TeamsData?.Values
            .FirstOrDefault(t => string.Equals(t.Side, side, StringComparison.OrdinalIgnoreCase));
        return team is null ? null : (short)team.Score;
    }

    /// <summary>
    /// Maps a raw Wyscout match to a dim_match entity
    /// competition_id, home_team_id and away_team_id are left null here
    /// The processor resolves those later by looking up the competition and teams from the match data
    /// </summary>
    public static DimMatch ToDimMatch(WyscoutMatchDto dto) => new()
    {
        WyMatchId = dto.WyId,
        MatchDate = ParseMatchDate(dto.DateUtc),
        Gameweek = dto.Gameweek,
        HomeScore = ScoreForSide(dto, "home"),
        AwayScore = ScoreForSide(dto, "away"),
        CompetitionId = null,
        HomeTeamId = null,
        AwayTeamId = null,
    };

    // =====================================================================
    // fact_match_event
    // =====================================================================

    /// Wyscout tags
    public const int TagAccurate = 1801;
    public const int TagNotAccurate = 1802;
    public const int TagGoal = 101;

    /// <summary>
    /// Returns the x of the positions entry at the given index, or null if absent
    /// </summary>
    internal static short? PositionX(WyscoutEventDto dto, int index) =>
        dto.Positions is { } p && index < p.Count ? (short)p[index].X : null;

    /// <summary>
    /// Returns the y of the positions entry at the given index, or null if absent
    /// </summary>
    internal static short? PositionY(WyscoutEventDto dto, int index) =>
        dto.Positions is { } p && index < p.Count ? (short)p[index].Y : null;

    /// <summary>
    /// Decodes the accuracy flag from the tag list: 
    /// - True when the accurate tag is present
    /// - False when the inaccurate tag is present
    /// - Null when neither applies
    /// </summary>
    internal static bool? DecodeIsAccurate(WyscoutEventDto dto)
    {
        if (dto.Tags is null)
            return null;
        if (dto.Tags.Any(t => t.Id == TagAccurate))
            return true;
        if (dto.Tags.Any(t => t.Id == TagNotAccurate))
            return false;
        return null;
    }

    /// <summary>
    /// Decodes the goal flag from the tag list:
    /// - True when the goal tag is present
    /// - False when the goal tag is absent
    /// </summary>
    internal static bool DecodeIsGoal(WyscoutEventDto dto) =>
        dto.Tags?.Any(t => t.Id == TagGoal) ?? false;

    /// <summary>
    /// Flattens the tag objects into the raw id array stored on the fact row
    /// </summary>
    internal static int[]? ExtractTagIds(WyscoutEventDto dto) =>
        dto.Tags is null ? null : dto.Tags.Select(t => t.Id).ToArray();

    /// <summary>
    /// Maps a raw Wyscout event to a fact_match_event row
    /// match_id, player_id, team_id, event_type_id, sub_event_type_id are left null here
    /// xg and xt are also left null: they are produced later by the spatial models
    /// </summary>
    public static FactMatchEvent ToFactMatchEvent(
        WyscoutEventDto dto,
        int matchId,
        int? playerId,
        int? teamId,
        short? eventTypeId,
        short? subEventTypeId) => new()
    {
        WyEventId = dto.Id,
        MatchId = matchId,
        PlayerId = playerId,
        TeamId = teamId,
        EventTypeId = eventTypeId,
        SubEventTypeId = subEventTypeId,
        MatchPeriod = dto.MatchPeriod,
        EventSec = dto.EventSec,
        PosOrigX = PositionX(dto, 0),
        PosOrigY = PositionY(dto, 0),
        PosDestX = PositionX(dto, 1),
        PosDestY = PositionY(dto, 1),
        Tags = ExtractTagIds(dto),
        IsAccurate = DecodeIsAccurate(dto),
        IsGoal = DecodeIsGoal(dto),
        Xg = null,
        Xt = null,
    };
}