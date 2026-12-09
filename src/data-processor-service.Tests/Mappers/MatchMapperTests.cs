using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout dim_match to DTO mapping
/// </summary>
public class MatchMapperTests
{
   // ---------- match date parsing ----------

    [Fact]
    public void ParseMatchDate_keeps_date_drops_time()
    {
        Assert.Equal(new DateOnly(2018, 5, 13), MatchMapper.ParseMatchDate("2018-05-13 14:00:00"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-date")]
    public void ParseMatchDate_returns_null_for_bad_input(string? input)
    {
        Assert.Null(MatchMapper.ParseMatchDate(input));
    }

    // ---------- match side helpers ----------

    private static WyscoutMatchDto SampleMatch() => new()
    {
        WyId = 2500089,
        CompetitionId = 364,
        DateUtc = "2018-05-13 14:00:00",
        Gameweek = 38,
        TeamsData = new Dictionary<string, WyscoutMatchTeam>
        {
            ["1646"] = new WyscoutMatchTeam { TeamId = 1646, Side = "home", Score = 1 },
            ["1659"] = new WyscoutMatchTeam { TeamId = 1659, Side = "away", Score = 2 },
        },
    };

    [Fact]
    public void WyTeamIdForSide_returns_correct_side()
    {
        var dto = SampleMatch();
        Assert.Equal(1646, MatchMapper.WyTeamIdForSide(dto, "home"));
        Assert.Equal(1659, MatchMapper.WyTeamIdForSide(dto, "away"));
    }

    [Fact]
    public void WyTeamIdForSide_returns_null_when_teamsData_missing()
    {
        var dto = new WyscoutMatchDto { WyId = 1, CompetitionId = 364, TeamsData = null };
        Assert.Null(MatchMapper.WyTeamIdForSide(dto, "home"));
    }

    [Fact]
    public void ScoreForSide_reads_full_time_score()
    {
        var dto = SampleMatch();
        Assert.Equal((short)1, MatchMapper.ScoreForSide(dto, "home"));
        Assert.Equal((short)2, MatchMapper.ScoreForSide(dto, "away"));
    }

    // ---------- match mapping ----------

    [Fact]
    public void ToDimMatch_maps_core_fields_and_leaves_fks_null()
    {
        var dto = SampleMatch();

        var dim = MatchMapper.ToDimMatch(dto);

        Assert.Equal(2500089, dim.WyMatchId);
        Assert.Equal(new DateOnly(2018, 5, 13), dim.MatchDate);
        Assert.Equal(38, dim.Gameweek);
        Assert.Equal((short)1, dim.HomeScore);
        Assert.Equal((short)2, dim.AwayScore);
        // Surrogate FKs are resolved by the processor, not the pure mapper.
        Assert.Null(dim.CompetitionId);
        Assert.Null(dim.HomeTeamId);
        Assert.Null(dim.AwayTeamId);
    }
}