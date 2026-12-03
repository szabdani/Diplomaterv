using DataProcessor.Model;

namespace DataProcessor.Processing;

/// <summary>
/// Pure mapping functions from raw Wyscout DTOs to warehouse dimension entities
/// These can be unit-tested in isolation, without any database or I/O
/// </summary>
public static class DimensionMapper
{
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
    /// Returns true if a team is in scope for the warehouse (domestic clubs only)
    /// </summary>
    public static bool IsInScope(WyscoutTeamDto team) =>
        string.Equals(team.Type, ClubType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Maps a raw Wyscout competition to a dim_competition entity
    /// </summary>
    public static DimCompetition ToDimCompetition(WyscoutCompetitionDto dto) => new()
    {
        WyCompetitionId = dto.WyId,
        Name = dto.Name ?? string.Empty,
        Country = dto.Area?.Name ?? string.Empty,
    };

    /// <summary>
    /// Maps a raw Wyscout team to a dim_team entity
    /// </summary>
    public static DimTeam ToDimTeam(WyscoutTeamDto dto) => new()
    {
        WyTeamId = dto.WyId,
        OfficialName = dto.OfficialName ?? dto.Name ?? string.Empty,
        ShortName = dto.Name,
        CompetitionId = null, // the ETL resolves this later by looking up the competition from match data
    };
}
