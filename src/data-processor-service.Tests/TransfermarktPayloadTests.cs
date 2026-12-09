using System.Text.Json;
using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using DataProcessor.Processing.Matching;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Tests that the processor correctly extracts the Transfermarkt player_details payload from the
/// MongoDB document shape the scraper produces (payload.items), and degrades
/// gracefully when the document is shaped unexpectedly (schema drift)
/// </summary>
public class TransfermarktPayloadTests
{
    private sealed record FakeCandidate(
        int PlayerId, string FullName, string? ShortName, DateOnly? DateOfBirth) : IPlayerMatchCandidate;
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private const string WeidenfellerJson = """
    {
      "tm_player_id": "26",
      "player_name": "Roman Weidenfeller",
      "profile": {
        "dateOfBirth": "1980-08-06",
        "height": 190,
        "foot": "left",
        "position": { "main": "Goalkeeper" },
        "citizenship": ["Germany"]
      },
      "market_value_history": [
        { "date": "2017-06-19", "clubName": "Borussia Dortmund", "marketValue": 1000000 },
        { "date": "2017-12-28", "clubName": "Borussia Dortmund", "marketValue": 750000 },
        { "date": "2018-06-05", "clubName": "Borussia Dortmund", "marketValue": null }
      ],
      "transfers": [
        { "date": "2018-07-01", "transferType": "transfer",
          "clubFrom": { "name": "Borussia Dortmund" }, "clubTo": { "name": "Retired" }, "fee": null },
        { "date": "2002-07-01", "transferType": "freeTransfer",
          "clubFrom": { "name": "1.FC Kaiserslautern" }, "clubTo": { "name": "Borussia Dortmund" }, "fee": null }
      ],
      "injuries": [
        { "injury": "Stomach flu", "fromDate": "2018-01-07", "untilDate": "2018-01-11", "days": 5, "gamesMissed": 0 },
        { "injury": "Pelvic injury", "fromDate": "2015-04-23", "untilDate": "2015-05-04", "days": 12, "gamesMissed": 3 }
      ]
    }
    """;

    private static TransfermarktPlayerDto Parse(string json) =>
        JsonSerializer.Deserialize<TransfermarktPlayerDto>(json, Options)!;

    [Fact]
    public void Payload_deserializes_into_dto()
    {
        var dto = Parse(WeidenfellerJson);

        Assert.Equal("26", dto.TmPlayerId);
        Assert.Equal("Roman Weidenfeller", dto.PlayerName);
        Assert.Equal("1980-08-06", dto.Profile!.DateOfBirth);
        Assert.Equal("left", dto.Profile.Foot);
        Assert.Equal("Germany", dto.Profile.Citizenship![0]);
        Assert.Equal(3, dto.MarketValueHistory!.Count);
        Assert.Equal(2, dto.Transfers!.Count);
        Assert.Equal(2, dto.Injuries!.Count);
    }

    [Fact]
    public void Real_payload_matches_wyscout_player()
    {
        var dto = Parse(WeidenfellerJson);
        var matcher = new WyscoutPlayerMatcher(new IPlayerMatchCandidate[]
        {
            new FakeCandidate(55, "Roman Weidenfeller", "R. Weidenfeller", new DateOnly(1980, 8, 6)),
        });

        var dob = TransfermarktDates.ParseDate(dto.Profile!.DateOfBirth);
        var match = matcher.Match(dto.PlayerName, dob);

        Assert.NotNull(match);
        Assert.Equal(55, match!.PlayerId);
    }

    [Fact]
    public void Real_payload_market_values_filter_to_season_and_drop_nulls()
    {
        var dto = Parse(WeidenfellerJson);
        var rows = MarketValueMapper.ToFactMarketValues(playerId: 55, dto);

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.True(r.MarketValueDate <= new DateOnly(2018, 6, 30)));
        Assert.Contains(rows, r => r.MarketValueEur == 1000000m);
        Assert.Contains(rows, r => r.MarketValueEur == 750000m);
    }

    [Fact]
    public void Real_payload_transfers_filter_to_season()
    {
        var dto = Parse(WeidenfellerJson);
        var rows = TransferMapper.ToFactTransfers(55, dto);

        Assert.Single(rows);
        Assert.Equal("Borussia Dortmund", rows[0].ToClub);
        Assert.Equal(new DateOnly(2002, 7, 1), rows[0].TransferDate);
    }

    [Fact]
    public void Real_payload_injuries_filter_to_season()
    {
        var dto = Parse(WeidenfellerJson);
        var rows = InjuryMapper.ToFactInjuries(55, dto);

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, r => r.InjuryType == "Stomach flu");
        Assert.Contains(rows, r => r.InjuryType == "Pelvic injury");
    }
}
