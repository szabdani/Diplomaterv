using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a raw Wyscout match DTO to dim_match
/// </summary>
public static class MatchMapper
{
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
}