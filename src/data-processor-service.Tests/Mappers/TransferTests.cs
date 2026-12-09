using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Transfermarkt fact_transfer to DTO mapping
/// </summary>
public class TransferTests
{
   // ---------- transfers ----------

    [Theory]
    [InlineData("loan", true)]
    [InlineData("endOfLoan", true)]
    [InlineData("transfer", false)]
    [InlineData("freeTransfer", false)]
    [InlineData("internal", false)]
    [InlineData(null, false)]
    public void Transfer_loan_flag_from_type(string? type, bool expected)
    {
        Assert.Equal(expected, TransferMapper.IsLoan(type));
    }

    [Fact]
    public void Transfer_keeps_in_season_and_sets_clubs_fee_loan()
    {
        var dto = new TransfermarktPlayerDto
        {
            Transfers = new List<TmTransferEntry>
            {
                new()
                {
                    Date = "2017-07-01", TransferType = "internal", Fee = null,
                    ClubFrom = new TmClub { Name = "Dijon FCO U17" },
                    ClubTo = new TmClub { Name = "Dijon FCO B" },
                },
                new()  // after cutoff -> dropped
                {
                    Date = "2020-08-18", TransferType = "freeTransfer",
                    ClubFrom = new TmClub { Name = "Dijon FCO" },
                    ClubTo = new TmClub { Name = "UD Las Palmas" },
                },
            },
        };

        var rows = TransferMapper.ToFactTransfers(playerId: 7, dto);

        Assert.Single(rows);
        Assert.Equal(7, rows[0].PlayerId);
        Assert.Equal(new DateOnly(2017, 7, 1), rows[0].TransferDate);
        Assert.Equal("Dijon FCO U17", rows[0].FromClub);
        Assert.Equal("Dijon FCO B", rows[0].ToClub);
        Assert.Null(rows[0].FeeEur);
        Assert.False(rows[0].IsLoan);
    }

    [Fact]
    public void Transfer_keeps_undated_entry()
    {
        var dto = new TransfermarktPlayerDto
        {
            Transfers = new List<TmTransferEntry>
            {
                new() { Date = null, TransferType = "transfer", ClubTo = new TmClub { Name = "Retired" } },
            },
        };

        var rows = TransferMapper.ToFactTransfers(1, dto);
        Assert.Single(rows);
        Assert.Null(rows[0].TransferDate);
    }
}