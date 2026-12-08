using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a raw Wyscout competition DTO to a dim_competition entity
/// </summary>
public static class CompetitionMapper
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
    /// Maps a raw Wyscout competition to a dim_competition entity
    /// </summary>
    public static DimCompetition ToDimCompetition(WyscoutCompetitionDto dto) => new()
    {
        WyCompetitionId = dto.WyId,
        Name = WyscoutText.DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        Country = WyscoutText.DecodeWyscoutEscapes(dto.Area?.Name) ?? string.Empty,
    };
}