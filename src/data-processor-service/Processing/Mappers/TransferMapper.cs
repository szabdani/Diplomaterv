using DataProcessor.Model;

namespace DataProcessor.Processing.Mappers;

/// <summary>
/// Pure mapping from a Transfermarkt player DTO to a fact_transfer row
/// </summary>
public static class TransferMapper
{
    /// <summary>
    /// Transfer types that represent a loan move
    /// </summary>
    private static readonly HashSet<string> LoanTypes =
        new(StringComparer.OrdinalIgnoreCase) { "loan", "endOfLoan", "loanTransfer" };

    /// <summary>
    /// True when the transfer type denotes a loan or the end of one
    /// </summary>
    internal static bool IsLoan(string? transferType) =>
        transferType is not null && LoanTypes.Contains(transferType);

    /// <summary>
    /// Maps a Transfermarkt player DTO to a list of fact_transfer rows
    /// Only entries with a date within the analysed season are included
    /// </summary>
    public static List<FactTransfer> ToFactTransfers(int playerId, TransfermarktPlayerDto dto)
    {
        var rows = new List<FactTransfer>();
        if (dto.Transfers is null)
            return rows;

        foreach (var entry in dto.Transfers)
        {
            var date = TransfermarktDates.ParseDate(entry.Date);

            // A dated transfer after the cutoff is out of scope
            if (date is not null && !TransfermarktDates.WithinSeason(date))
                continue;

            rows.Add(new FactTransfer
            {
                PlayerId = playerId,
                TransferDate = date,
                FromClub = entry.ClubFrom?.Name,
                ToClub = entry.ClubTo?.Name,
                FeeEur = entry.Fee,
                IsLoan = IsLoan(entry.TransferType),
            });
        }
        return rows;
    }
}