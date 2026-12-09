using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Transfermarkt fact_market_value to DTO mapping
/// </summary>
public class MarketValueTests
{
    // ---------- market value ----------

    [Fact]
    public void MarketValue_keeps_only_valued_in_season_entries()
    {
        var dto = new TransfermarktPlayerDto
        {
            MarketValueHistory = new List<TmMarketValueEntry>
            {
                new() { Date = "2018-06-04", MarketValue = 500_000m, ClubName = "Dijon FCO B" }, // in scope
                new() { Date = "2018-09-06", MarketValue = 3_500_000m, ClubName = "Dijon FCO" },  // after cutoff
                new() { Date = "2018-06-05", MarketValue = null, ClubName = "Dortmund" },         // null value
            },
        };

        var rows = MarketValueMapper.ToFactMarketValues(playerId: 42, dto);

        Assert.Single(rows);
        Assert.Equal(42, rows[0].PlayerId);
        Assert.Equal(new DateOnly(2018, 6, 4), rows[0].MarketValueDate);
        Assert.Equal(500_000m, rows[0].MarketValueEur);
        Assert.Equal("Dijon FCO B", rows[0].ClubAtValuation);
    }

    [Fact]
    public void MarketValue_empty_when_no_history()
    {
        var rows = MarketValueMapper.ToFactMarketValues(1, new TransfermarktPlayerDto());
        Assert.Empty(rows);
    }
}