using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a Capology salary DTO to fact_player_salary
/// </summary>
public static class SalaryMapper
{
    /// <summary>
    /// Maps a Capology salary to a fact_player_salary entity
    /// </summary>
    public static FactPlayerSalary ToFactPlayerSalary(
        int playerId, int? teamId, string seasonLabel, CapologySalaryDto dto)
    {
        var weekly = WageParser.Parse(dto.WeeklyWage);
        var annual = WageParser.Parse(dto.AnnualWage);

        // Both wage fields carry the same currency for a given row
        // Prefer the weekly field's detection and fall back to the annual one.
        string currency = weekly.AmountEur is not null ? weekly.SourceCurrency
            : annual.AmountEur is not null ? annual.SourceCurrency
            : weekly.SourceCurrency;

        return new FactPlayerSalary
        {
            PlayerId = playerId,
            TeamId = teamId,
            SeasonLabel = seasonLabel,
            WeeklyWageEur = weekly.AmountEur,
            AnnualWageEur = annual.AmountEur,
            SourceCurrency = currency,
        };
    }
}
