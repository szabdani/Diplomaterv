using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Fills gaps in a dim_player row from the richer Transfermarkt profile
/// </summary>
public static class PlayerEnrichment
{
    /// <summary>
    /// Applies Transfermarkt enrichment for fileds that are missing in the dim_player row
    /// Returns true if any field changed, so the caller can decide whether to update the database row
    /// </summary>
    public static bool Enrich(DimPlayer player, TransfermarktPlayerDto dto)
    {
        bool changed = false;

        // The cross-source link is always set from Transfermarkt
        if (player.TmPlayerId != dto.TmPlayerId && !string.IsNullOrWhiteSpace(dto.TmPlayerId))
        {
            player.TmPlayerId = dto.TmPlayerId;
            changed = true;
        }

        // Names: only backfill when Wyscout left them empty
        if (string.IsNullOrWhiteSpace(player.FullName) && !string.IsNullOrWhiteSpace(dto.PlayerName))
        {
            player.FullName = dto.PlayerName!;
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(player.ShortName) && !string.IsNullOrWhiteSpace(dto.PlayerName))
        {
            player.ShortName = dto.PlayerName;
            changed = true;
        }

        var profile = dto.Profile;
        if (profile is null)
            return changed;

        if (player.DateOfBirth is null)
        {
            var dob = TransfermarktDates.ParseDate(profile.DateOfBirth);
            if (dob is not null)
            {
                player.DateOfBirth = dob;
                changed = true;
            }
        }

        if (string.IsNullOrWhiteSpace(player.Nationality))
        {
            var nationality = profile.Citizenship?.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));
            if (!string.IsNullOrWhiteSpace(nationality))
            {
                player.Nationality = nationality;
                changed = true;
            }
        }

        if (string.IsNullOrWhiteSpace(player.Foot) && !string.IsNullOrWhiteSpace(profile.Foot))
        {
            player.Foot = profile.Foot;
            changed = true;
        }

        if (player.HeightCm is null && profile.Height is > 0)
        {
            player.HeightCm = profile.Height;
            changed = true;
        }
        return changed;
    }
}