using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a raw Wyscout event DTO to a fact_match_event row
/// </summary>
public static class MatchEventMapper
{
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