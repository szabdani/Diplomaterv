using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a Transfermarkt player DTO to a fact_injury row
/// </summary>
public static class InjuryMapper
{
    /// <summary>
    /// Maps a Transfermarkt player DTO to a list of fact_injury rows
    /// Only entries with a start date within the cutoff are included
    /// </summary>
    public static List<FactInjury> ToFactInjuries(int playerId, TransfermarktPlayerDto dto)
    {
        var rows = new List<FactInjury>();
        if (dto.Injuries is null)
            return rows;

        foreach (var entry in dto.Injuries)
        {
            var fromDate = TransfermarktDates.ParseDate(entry.FromDate);

            // A dated injury starting after the cutoff is out of scope
            if (fromDate is not null && !TransfermarktDates.WithinSeason(fromDate))
                continue;

            rows.Add(new FactInjury
            {
                PlayerId = playerId,
                InjuryType = entry.Injury,
                FromDate = fromDate,
                UntilDate = TransfermarktDates.ParseDate(entry.UntilDate),
                DaysOut = entry.Days,
                GamesMissed = entry.GamesMissed,
            });
        }
        return rows;
    }
}