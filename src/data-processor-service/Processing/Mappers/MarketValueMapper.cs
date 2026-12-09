using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a Transfermarkt player DTO to a fact_market_value row
/// </summary>
public static class MarketValueMapper
{
    /// <summary>
    /// Maps a Transfermarkt player DTO to a list of fact_market_value rows
    /// Only entries with a non-null market value and a date within the analysed season are included
    /// </summary>
    public static List<FactMarketValue> ToFactMarketValues(int playerId, TransfermarktPlayerDto dto)
    {
        var rows = new List<FactMarketValue>();
        if (dto.MarketValueHistory is null)
            return rows;

        foreach (var entry in dto.MarketValueHistory)
        {
            var date = TransfermarktDates.ParseDate(entry.Date);

            // market_value_eur and market_value_date are required
            if (entry.MarketValue is not { } value || !TransfermarktDates.WithinSeason(date))
                continue;

            rows.Add(new FactMarketValue
            {
                PlayerId = playerId,
                MarketValueDate = date!.Value,
                MarketValueEur = value,
                ClubAtValuation = entry.ClubName,
            });
        }
        return rows;
    }
}