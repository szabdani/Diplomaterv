using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a raw Wyscout player DTO to dim_player entity
/// Plus mapping the dim_position entity
/// </summary>
public static class PlayerMapper
{
    /// <summary>
    /// Builds the full_name from the Wyscout first/middle/last name parts 
    /// Falls back to the decoded shortName, then to an empty string, so the NOT NULL full_name column is always satisfied
    /// </summary>
    internal static string ComposeFullName(WyscoutPlayerDto dto)
    {
        var parts = new[] { dto.FirstName, dto.MiddleName, dto.LastName }
            .Select(WyscoutText.DecodeWyscoutEscapes)
            .Where(p => !string.IsNullOrWhiteSpace(p));

        var full = string.Join(' ', parts).Trim();
        if (!string.IsNullOrEmpty(full))
            return full;

        return WyscoutText.DecodeWyscoutEscapes(dto.ShortName) ?? string.Empty;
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

    /// <summary>
    /// Maps a raw Wyscout player to a dim_player entity
    /// position_id, current_team_id, tm_player_id, and cap_matched are left null here. They are updated after the entity is created
    /// </summary>
    public static DimPlayer ToDimPlayer(WyscoutPlayerDto dto) => new()
    {
        WyPlayerId = dto.WyId,
        FullName = ComposeFullName(dto),
        ShortName = WyscoutText.DecodeWyscoutEscapes(dto.ShortName),
        DateOfBirth = ParseBirthDate(dto.BirthDate),
        Nationality = WyscoutText.DecodeWyscoutEscapes(dto.PassportArea?.Name),
        Foot = NormaliseFoot(dto.Foot),
        HeightCm = dto.Height is > 0 ? dto.Height : null,
        WeightKg = dto.Weight is > 0 ? dto.Weight : null,
        PositionId = null,
        CurrentTeamId = null,
        TmPlayerId = null,
        CapMatched = false,
    };
}