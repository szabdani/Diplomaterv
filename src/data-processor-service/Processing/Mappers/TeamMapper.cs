using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a raw Wyscout team DTO to a dim_team entity
/// </summary>
public static class TeamMapper
{
    /// <summary>
    /// Returns true if a team is in scope for the warehouse (domestic clubs only)
    /// </summary>
    public static bool IsInScope(WyscoutTeamDto team) =>
        string.Equals(team.Type, CompetitionMapper.ClubType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Maps a raw Wyscout team to a dim_team entity
    /// </summary>
    public static DimTeam ToDimTeam(WyscoutTeamDto dto) => new()
    {
        WyTeamId = dto.WyId,
        OfficialName = WyscoutText.DecodeWyscoutEscapes(dto.OfficialName) ?? WyscoutText.DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        ShortName = WyscoutText.DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        CompetitionId = null, // the ETL resolves this later by looking up the competition from match data
    };
}