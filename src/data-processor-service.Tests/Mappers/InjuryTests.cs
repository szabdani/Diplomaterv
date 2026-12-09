using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Transfermarkt fact_injury to DTO mapping
/// </summary>
public class InjuryTests
{
    // ---------- injuries ----------

    [Fact]
    public void Injury_keeps_in_season_and_maps_fields()
    {
        var dto = new TransfermarktPlayerDto
        {
            Injuries = new List<TmInjuryEntry>
            {
                new() { Injury = "Rest", FromDate = "2017-07-11", UntilDate = "2017-07-11", Days = 1, GamesMissed = 0 },
                new() { Injury = "Shoulder injury", FromDate = "2022-03-10", UntilDate = "2022-06-10", Days = 93, GamesMissed = 14 }, // after cutoff
            },
        };

        var rows = InjuryMapper.ToFactInjuries(playerId: 9, dto);

        Assert.Single(rows);
        Assert.Equal(9, rows[0].PlayerId);
        Assert.Equal("Rest", rows[0].InjuryType);
        Assert.Equal(new DateOnly(2017, 7, 11), rows[0].FromDate);
        Assert.Equal(new DateOnly(2017, 7, 11), rows[0].UntilDate);
        Assert.Equal(1, rows[0].DaysOut);
        Assert.Equal(0, rows[0].GamesMissed);
    }
}