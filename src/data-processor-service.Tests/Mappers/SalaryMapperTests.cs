using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Capology fact_player_salary to DTO mapping
/// </summary>
public class SalaryMapperTests
{
    [Fact]
    public void Maps_keys_season_and_converted_pound_wages()
    {
        var dto = new CapologySalaryDto
        {
            Player = "Mesut Özil",
            WeeklyWage = "£ 350,000",
            AnnualWage = "£ 18,200,000",
        };

        var fact = SalaryMapper.ToFactPlayerSalary(playerId: 42, teamId: 7, seasonLabel: "2017-2018", dto);

        Assert.Equal(42, fact.PlayerId);
        Assert.Equal(7, fact.TeamId);
        Assert.Equal("2017-2018", fact.SeasonLabel);
        Assert.Equal(399000m, fact.WeeklyWageEur);        // 350,000 * 1.14
        Assert.Equal(20748000m, fact.AnnualWageEur);      // 18,200,000 * 1.14
        Assert.Equal("GBP", fact.SourceCurrency);
    }

    [Fact]
    public void Maps_euro_wages_without_conversion()
    {
        var dto = new CapologySalaryDto
        {
            Player = "Paulo Dybala",
            WeeklyWage = "€ 246,731",
            AnnualWage = "€ 12,830,000",
        };

        var fact = SalaryMapper.ToFactPlayerSalary(playerId: 1, teamId: 2, seasonLabel: "2017-2018", dto);

        Assert.Equal(246731m, fact.WeeklyWageEur);
        Assert.Equal(12830000m, fact.AnnualWageEur);
        Assert.Equal("EUR", fact.SourceCurrency);
    }

    [Fact]
    public void No_wage_player_gets_a_row_with_null_amounts()
    {
        var dto = new CapologySalaryDto
        {
            Player = "Chuba Akpom",
            WeeklyWage = "-",
            AnnualWage = "-",
        };

        var fact = SalaryMapper.ToFactPlayerSalary(playerId: 9, teamId: 3, seasonLabel: "2017-2018", dto);

        Assert.Equal(9, fact.PlayerId);
        Assert.Null(fact.WeeklyWageEur);
        Assert.Null(fact.AnnualWageEur);
        // Currency is still recorded even when the amount is missing.
        Assert.Equal("EUR", fact.SourceCurrency);
    }

    [Fact]
    public void Null_team_is_allowed()
    {
        var dto = new CapologySalaryDto { Player = "x", WeeklyWage = "€ 1,000", AnnualWage = "€ 52,000" };
        var fact = SalaryMapper.ToFactPlayerSalary(playerId: 5, teamId: null, seasonLabel: "2017-2018", dto);
        Assert.Null(fact.TeamId);
        Assert.Equal(1000m, fact.WeeklyWageEur);
    }
}