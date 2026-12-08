using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout fact_match_event to DTO mapping
/// </summary>
public class MatchEventMapperTests
{
   // ---------- event position / tag helpers ----------

    private static WyscoutEventDto SamplePassEvent() => new()
    {
        Id = 177959171,
        MatchId = 2499719,
        PlayerId = 25413,
        TeamId = 1609,
        EventId = 8,
        SubEventId = 85,
        MatchPeriod = "1H",
        EventSec = 2.75f,
        Positions = new List<WyscoutPosition>
        {
            new() { X = 49, Y = 49 },
            new() { X = 31, Y = 78 },
        },
        Tags = new List<WyscoutTag> { new() { Id = MatchEventMapper.TagAccurate } },
    };

    [Fact]
    public void PositionX_Y_read_origin_and_destination()
    {
        var dto = SamplePassEvent();
        Assert.Equal((short)49, MatchEventMapper.PositionX(dto, 0));
        Assert.Equal((short)49, MatchEventMapper.PositionY(dto, 0));
        Assert.Equal((short)31, MatchEventMapper.PositionX(dto, 1));
        Assert.Equal((short)78, MatchEventMapper.PositionY(dto, 1));
    }

    [Fact]
    public void PositionX_returns_null_when_destination_missing()
    {
        var dto = new WyscoutEventDto
        {
            Id = 1,
            Positions = new List<WyscoutPosition> { new() { X = 50, Y = 50 } },
        };
        Assert.Equal((short)50, MatchEventMapper.PositionX(dto, 0));
        Assert.Null(MatchEventMapper.PositionX(dto, 1));
        Assert.Null(MatchEventMapper.PositionY(dto, 1));
    }

    [Fact]
    public void PositionX_returns_null_when_positions_missing()
    {
        var dto = new WyscoutEventDto { Id = 1, Positions = null };
        Assert.Null(MatchEventMapper.PositionX(dto, 0));
    }

    [Theory]
    [InlineData(MatchEventMapper.TagAccurate, true)]
    [InlineData(MatchEventMapper.TagNotAccurate, false)]
    public void DecodeIsAccurate_reads_accuracy_tags(int tagId, bool expected)
    {
        var dto = new WyscoutEventDto { Id = 1, Tags = new List<WyscoutTag> { new() { Id = tagId } } };
        Assert.Equal(expected, MatchEventMapper.DecodeIsAccurate(dto));
    }

    [Fact]
    public void DecodeIsAccurate_null_when_no_accuracy_tag()
    {
        var dto = new WyscoutEventDto { Id = 1, Tags = new List<WyscoutTag> { new() { Id = 701 } } };
        Assert.Null(MatchEventMapper.DecodeIsAccurate(dto));
    }

    [Fact]
    public void DecodeIsAccurate_null_when_tags_missing()
    {
        var dto = new WyscoutEventDto { Id = 1, Tags = null };
        Assert.Null(MatchEventMapper.DecodeIsAccurate(dto));
    }

    [Fact]
    public void DecodeIsGoal_true_only_when_goal_tag_present()
    {
        var goal = new WyscoutEventDto { Id = 1, Tags = new List<WyscoutTag> { new() { Id = MatchEventMapper.TagGoal } } };
        var notGoal = new WyscoutEventDto { Id = 2, Tags = new List<WyscoutTag> { new() { Id = MatchEventMapper.TagAccurate } } };
        var noTags = new WyscoutEventDto { Id = 3, Tags = null };
        Assert.True(MatchEventMapper.DecodeIsGoal(goal));
        Assert.False(MatchEventMapper.DecodeIsGoal(notGoal));
        Assert.False(MatchEventMapper.DecodeIsGoal(noTags));
    }

    [Fact]
    public void ExtractTagIds_flattens_ids()
    {
        var dto = new WyscoutEventDto
        {
            Id = 1,
            Tags = new List<WyscoutTag> { new() { Id = 1801 }, new() { Id = 1401 } },
        };
        Assert.Equal(new[] { 1801, 1401 }, MatchEventMapper.ExtractTagIds(dto));
        Assert.Null(MatchEventMapper.ExtractTagIds(new WyscoutEventDto { Id = 2, Tags = null }));
    }

    // ---------- event mapping ----------

    [Fact]
    public void ToFactMatchEvent_maps_payload_and_takes_resolved_fks()
    {
        var dto = SamplePassEvent();

        var fact = MatchEventMapper.ToFactMatchEvent(
            dto, matchId: 10, playerId: 500, teamId: 42, eventTypeId: 8, subEventTypeId: 31);

        Assert.Equal(177959171, fact.WyEventId);
        Assert.Equal(10, fact.MatchId);
        Assert.Equal(500, fact.PlayerId);
        Assert.Equal(42, fact.TeamId);
        Assert.Equal((short)8, fact.EventTypeId);
        Assert.Equal((short)31, fact.SubEventTypeId);
        Assert.Equal("1H", fact.MatchPeriod);
        Assert.Equal(2.75f, fact.EventSec);
        Assert.Equal((short)49, fact.PosOrigX);
        Assert.Equal((short)78, fact.PosDestY);
        Assert.Equal(new[] { MatchEventMapper.TagAccurate }, fact.Tags);
        Assert.True(fact.IsAccurate);
        Assert.False(fact.IsGoal);
        // xg/xt are produced later by the spatial models, not from the raw payload.
        Assert.Null(fact.Xg);
        Assert.Null(fact.Xt);
    }

    [Fact]
    public void ToFactMatchEvent_allows_null_fks_for_offside_and_non_player_events()
    {
        // An Offside event: no sub-event, no player attribution.
        var dto = new WyscoutEventDto
        {
            Id = 999,
            MatchId = 2499719,
            EventId = 6,
            SubEventId = null,     // the dataset's empty-string subEventId -> null
            MatchPeriod = "2H",
            Positions = new List<WyscoutPosition> { new() { X = 60, Y = 40 } },
            Tags = null,
        };

        // Act
        var fact = MatchEventMapper.ToFactMatchEvent(
            dto, matchId: 10, playerId: null, teamId: 42, eventTypeId: 6, subEventTypeId: null);

        Assert.Equal((short)6, fact.EventTypeId);
        Assert.Null(fact.SubEventTypeId);
        Assert.Null(fact.PlayerId);
        Assert.Null(fact.PosDestX);  // only one position
        Assert.Null(fact.IsAccurate);
        Assert.False(fact.IsGoal);
    }
}