using DataProcessor.Processing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout -> dimension mapping. No database involved
/// These assert the field mapping and hygine filters
/// </summary>
public class DimensionMapperTests
{
    // ---------- competition scope ----------

    [Theory]
    [InlineData("club", true)]
    [InlineData("Club", true)]   // case-insensitive
    [InlineData("national", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Competition_IsInScope_only_for_club_type(string? type, bool expected)
    {
        var dto = new WyscoutCompetitionDto { WyId = 1, Name = "x", Type = type };
        Assert.Equal(expected, DimensionMapper.IsInScope(dto));
    }

    [Theory]
    [InlineData("club", true)]
    [InlineData("national", false)]
    [InlineData(null, false)]
    public void Team_IsInScope_only_for_club_type(string? type, bool expected)
    {
        var dto = new WyscoutTeamDto { WyId = 1, Name = "x", Type = type };
        Assert.Equal(expected, DimensionMapper.IsInScope(dto));
    }

    // ---------- competition mapping ----------

    [Fact]
    public void ToDimCompetition_maps_id_name_and_country()
    {
        var dto = new WyscoutCompetitionDto
        {
            WyId = 524,
            Name = "Italian first division",
            Area = new WyscoutArea { Name = "Italy", Alpha3Code = "ITA" },
            Type = "club",
        };

        var dim = DimensionMapper.ToDimCompetition(dto);

        Assert.Equal(524, dim.WyCompetitionId);
        Assert.Equal("Italian first division", dim.Name);
        Assert.Equal("Italy", dim.Country);
        // Non-Wyscout references are resolved later, not from this payload.
        Assert.Null(dim.TmCompetitionId);
        Assert.Null(dim.CapCompetitionSlug);
    }

    [Fact]
    public void ToDimCompetition_handles_missing_area_and_name()
    {
        var dto = new WyscoutCompetitionDto { WyId = 7, Name = null, Area = null, Type = "club" };

        var dim = DimensionMapper.ToDimCompetition(dto);

        Assert.Equal(7, dim.WyCompetitionId);
        Assert.Equal(string.Empty, dim.Name);
        Assert.Equal(string.Empty, dim.Country);
    }

    // ---------- team mapping ----------

    [Fact]
    public void ToDimTeam_prefers_officialName_and_keeps_name_as_short()
    {
        var dto = new WyscoutTeamDto
        {
            WyId = 3157,
            Name = "Internazionale",
            OfficialName = "FC Internazionale Milano",
            Area = new WyscoutArea { Name = "Italy" },
            Type = "club",
        };

        var dim = DimensionMapper.ToDimTeam(dto);

        Assert.Equal(3157, dim.WyTeamId);
        Assert.Equal("FC Internazionale Milano", dim.OfficialName);
        Assert.Equal("Internazionale", dim.ShortName);
        // teams.json carries no competition link; it is set later from matches.
        Assert.Null(dim.CompetitionId);
    }

    [Fact]
    public void ToDimTeam_falls_back_to_name_when_officialName_missing()
    {
        var dto = new WyscoutTeamDto { WyId = 9, Name = "Lazio", OfficialName = null, Type = "club" };

        var dim = DimensionMapper.ToDimTeam(dto);

        Assert.Equal("Lazio", dim.OfficialName);
        Assert.Equal("Lazio", dim.ShortName);
    }

    // ---------- Wyscout literal "\uXXXX" decoding ----------

    [Theory]
    // The strings on the left are exactly how they arrive from teams.json: a real
    // backslash + "uXXXX" text, which C# writes with a doubled backslash here.
    [InlineData("Deportivo Alav\\u00e9s", "Deportivo Alavés")]
    [InlineData("FC Bayern M\\u00fcnchen", "FC Bayern München")]
    [InlineData("Club Atl\\u00e9tico de Madrid", "Club Atlético de Madrid")]
    [InlineData("1. FC K\\u00f6ln", "1. FC Köln")]
    [InlineData("AS Saint-\\u00c9tienne", "AS Saint-Étienne")]           // uppercase hex letters
    [InlineData("Societ\\u00e0 Polisportiva Ars et Labor 2013", "Società Polisportiva Ars et Labor 2013")]
    [InlineData("Arsenal FC", "Arsenal FC")]                             // plain ASCII, unchanged
    [InlineData("", "")]
    [InlineData(null, null)]
    public void DecodeWyscoutEscapes_turns_literal_escapes_into_characters(string? input, string? expected)
    {
        Assert.Equal(expected, DimensionMapper.DecodeWyscoutEscapes(input));
    }

    [Fact]
    public void ToDimTeam_decodes_escaped_names()
    {
        // As stored in the public Wyscout teams.json for wyId 696.
        var dto = new WyscoutTeamDto
        {
            WyId = 696,
            Name = "Deportivo Alav\\u00e9s",
            OfficialName = "Deportivo Alav\\u00e9s",
            Type = "club",
        };

        var dim = DimensionMapper.ToDimTeam(dto);

        Assert.Equal("Deportivo Alavés", dim.OfficialName);
        Assert.Equal("Deportivo Alavés", dim.ShortName);
    }

    [Fact]
    public void ToDimCompetition_decodes_escaped_country()
    {
        var dto = new WyscoutCompetitionDto
        {
            WyId = 1,
            Name = "x",
            Area = new WyscoutArea { Name = "M\\u00e9xico" },
            Type = "club",
        };

        var dim = DimensionMapper.ToDimCompetition(dto);

        Assert.Equal("México", dim.Country);
    }

    // ---------- position mapping ----------

    [Fact]
    public void ToDimPosition_maps_code_name_and_coarse_group()
    {
        var role = new WyscoutRole { Code2 = "GK", Code3 = "GKP", Name = "Goalkeeper" };

        var dim = DimensionMapper.ToDimPosition(role);

        Assert.NotNull(dim);
        Assert.Equal("GK", dim!.WyPositionCode);
        Assert.Equal("Goalkeeper", dim.WyPositionName);
        // Until Transfermarkt detail arrives, the peer group mirrors the coarse role.
        Assert.Equal("Goalkeeper", dim.PositionGroup);
        Assert.Null(dim.TmDetailedName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToDimPosition_returns_null_when_code_missing(string? code2)
    {
        var role = new WyscoutRole { Code2 = code2, Name = "Unknown" };
        Assert.Null(DimensionMapper.ToDimPosition(role));
    }

    [Fact]
    public void ToDimPosition_returns_null_for_null_role()
    {
        Assert.Null(DimensionMapper.ToDimPosition(null));
    }

    // ---------- full name composition ----------

    [Fact]
    public void ComposeFullName_joins_parts_and_skips_empty_middle()
    {
        var dto = new WyscoutPlayerDto { FirstName = "Harun", MiddleName = "", LastName = "Tekin" };
        Assert.Equal("Harun Tekin", DimensionMapper.ComposeFullName(dto));
    }

    [Fact]
    public void ComposeFullName_decodes_escaped_parts()
    {
        // As stored in the public Wyscout players.json.
        var dto = new WyscoutPlayerDto { FirstName = "Ibrahima", MiddleName = "", LastName = "Konat\\u00e9" };
        Assert.Equal("Ibrahima Konaté", DimensionMapper.ComposeFullName(dto));
    }

    [Fact]
    public void ComposeFullName_falls_back_to_shortName_when_no_parts()
    {
        var dto = new WyscoutPlayerDto { FirstName = "", MiddleName = "", LastName = "", ShortName = "C. Traor\\u00e9" };
        Assert.Equal("C. Traoré", DimensionMapper.ComposeFullName(dto));
    }

    // ---------- foot / birthDate / height normalisation ----------

    [Theory]
    [InlineData("right", "right")]
    [InlineData("left", "left")]
    [InlineData("both", "both")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    [InlineData("null", null)]   // the dataset uses the literal text "null" for unknown
    [InlineData("NULL", null)]
    public void NormaliseFoot_maps_unknowns_to_null(string? input, string? expected)
    {
        Assert.Equal(expected, DimensionMapper.NormaliseFoot(input));
    }

    [Fact]
    public void ParseBirthDate_parses_iso_date()
    {
        Assert.Equal(new DateOnly(1989, 6, 17), DimensionMapper.ParseBirthDate("1989-06-17"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-date")]
    public void ParseBirthDate_returns_null_for_bad_input(string? input)
    {
        Assert.Null(DimensionMapper.ParseBirthDate(input));
    }

    // ---------- player mapping ----------

    [Fact]
    public void ToDimPlayer_maps_core_fields_and_leaves_fks_null()
    {
        var dto = new WyscoutPlayerDto
        {
            WyId = 32777,
            FirstName = "Harun",
            MiddleName = "",
            LastName = "Tekin",
            ShortName = "H. Tekin",
            BirthDate = "1989-06-17",
            Foot = "right",
            Height = 187,
            Weight = 78,
            Role = new WyscoutRole { Code2 = "GK", Name = "Goalkeeper" },
            PassportArea = new WyscoutArea { Name = "Turkey" },
            CurrentTeamId = 4502,
        };

        var dim = DimensionMapper.ToDimPlayer(dto);

        Assert.Equal(32777, dim.WyPlayerId);
        Assert.Equal("Harun Tekin", dim.FullName);
        Assert.Equal("H. Tekin", dim.ShortName);
        Assert.Equal(new DateOnly(1989, 6, 17), dim.DateOfBirth);
        Assert.Equal("Turkey", dim.Nationality);
        Assert.Equal("right", dim.Foot);
        Assert.Equal(187, dim.HeightCm);
        Assert.Equal(78, dim.WeightKg);
        // Surrogate FKs are resolved by the processor, not the pure mapper.
        Assert.Null(dim.PositionId);
        Assert.Null(dim.CurrentTeamId);
        Assert.False(dim.CapMatched);
    }

    [Fact]
    public void ToDimPlayer_treats_zero_height_as_null()
    {
        var dto = new WyscoutPlayerDto { WyId = 1, LastName = "x", Height = 0 };
        Assert.Null(DimensionMapper.ToDimPlayer(dto).HeightCm);
    }

    [Fact]
    public void ToDimPlayer_treats_zero_weight_as_null()
    {
        var dto = new WyscoutPlayerDto { WyId = 1, LastName = "x", Weight = 0 };
        Assert.Null(DimensionMapper.ToDimPlayer(dto).WeightKg);
    }

    [Fact]
    public void ToDimPlayer_decodes_escaped_short_name_and_nationality()
    {
        var dto = new WyscoutPlayerDto
        {
            WyId = 2,
            FirstName = "Kolbeinn",
            LastName = "Sig\\u00fe\\u00f3rsson",
            ShortName = "K. Sig\\u00fe\\u00f3rsson",
            PassportArea = new WyscoutArea { Name = "Iceland" },
        };

        var dim = DimensionMapper.ToDimPlayer(dto);

        Assert.Equal("Kolbeinn Sigþórsson", dim.FullName);
        Assert.Equal("K. Sigþórsson", dim.ShortName);
        Assert.Equal("Iceland", dim.Nationality);
    }

    // ---------- match date parsing ----------

    [Fact]
    public void ParseMatchDate_keeps_date_drops_time()
    {
        Assert.Equal(new DateOnly(2018, 5, 13), DimensionMapper.ParseMatchDate("2018-05-13 14:00:00"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-date")]
    public void ParseMatchDate_returns_null_for_bad_input(string? input)
    {
        Assert.Null(DimensionMapper.ParseMatchDate(input));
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
        Assert.Equal(1646, DimensionMapper.WyTeamIdForSide(dto, "home"));
        Assert.Equal(1659, DimensionMapper.WyTeamIdForSide(dto, "away"));
    }

    [Fact]
    public void WyTeamIdForSide_returns_null_when_teamsData_missing()
    {
        var dto = new WyscoutMatchDto { WyId = 1, CompetitionId = 364, TeamsData = null };
        Assert.Null(DimensionMapper.WyTeamIdForSide(dto, "home"));
    }

    [Fact]
    public void ScoreForSide_reads_full_time_score()
    {
        var dto = SampleMatch();
        Assert.Equal((short)1, DimensionMapper.ScoreForSide(dto, "home"));
        Assert.Equal((short)2, DimensionMapper.ScoreForSide(dto, "away"));
    }

    // ---------- match mapping ----------

    [Fact]
    public void ToDimMatch_maps_core_fields_and_leaves_fks_null()
    {
        var dto = SampleMatch();

        var dim = DimensionMapper.ToDimMatch(dto);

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
        Tags = new List<WyscoutTag> { new() { Id = DimensionMapper.TagAccurate } },
    };

    [Fact]
    public void PositionX_Y_read_origin_and_destination()
    {
        var dto = SamplePassEvent();
        Assert.Equal((short)49, DimensionMapper.PositionX(dto, 0));
        Assert.Equal((short)49, DimensionMapper.PositionY(dto, 0));
        Assert.Equal((short)31, DimensionMapper.PositionX(dto, 1));
        Assert.Equal((short)78, DimensionMapper.PositionY(dto, 1));
    }

    [Fact]
    public void PositionX_returns_null_when_destination_missing()
    {
        var dto = new WyscoutEventDto
        {
            Id = 1,
            Positions = new List<WyscoutPosition> { new() { X = 50, Y = 50 } },
        };
        Assert.Equal((short)50, DimensionMapper.PositionX(dto, 0));
        Assert.Null(DimensionMapper.PositionX(dto, 1));
        Assert.Null(DimensionMapper.PositionY(dto, 1));
    }

    [Fact]
    public void PositionX_returns_null_when_positions_missing()
    {
        var dto = new WyscoutEventDto { Id = 1, Positions = null };
        Assert.Null(DimensionMapper.PositionX(dto, 0));
    }

    [Theory]
    [InlineData(DimensionMapper.TagAccurate, true)]
    [InlineData(DimensionMapper.TagNotAccurate, false)]
    public void DecodeIsAccurate_reads_accuracy_tags(int tagId, bool expected)
    {
        var dto = new WyscoutEventDto { Id = 1, Tags = new List<WyscoutTag> { new() { Id = tagId } } };
        Assert.Equal(expected, DimensionMapper.DecodeIsAccurate(dto));
    }

    [Fact]
    public void DecodeIsAccurate_null_when_no_accuracy_tag()
    {
        var dto = new WyscoutEventDto { Id = 1, Tags = new List<WyscoutTag> { new() { Id = 701 } } };
        Assert.Null(DimensionMapper.DecodeIsAccurate(dto));
    }

    [Fact]
    public void DecodeIsAccurate_null_when_tags_missing()
    {
        var dto = new WyscoutEventDto { Id = 1, Tags = null };
        Assert.Null(DimensionMapper.DecodeIsAccurate(dto));
    }

    [Fact]
    public void DecodeIsGoal_true_only_when_goal_tag_present()
    {
        var goal = new WyscoutEventDto { Id = 1, Tags = new List<WyscoutTag> { new() { Id = DimensionMapper.TagGoal } } };
        var notGoal = new WyscoutEventDto { Id = 2, Tags = new List<WyscoutTag> { new() { Id = DimensionMapper.TagAccurate } } };
        var noTags = new WyscoutEventDto { Id = 3, Tags = null };
        Assert.True(DimensionMapper.DecodeIsGoal(goal));
        Assert.False(DimensionMapper.DecodeIsGoal(notGoal));
        Assert.False(DimensionMapper.DecodeIsGoal(noTags));
    }

    [Fact]
    public void ExtractTagIds_flattens_ids()
    {
        var dto = new WyscoutEventDto
        {
            Id = 1,
            Tags = new List<WyscoutTag> { new() { Id = 1801 }, new() { Id = 1401 } },
        };
        Assert.Equal(new[] { 1801, 1401 }, DimensionMapper.ExtractTagIds(dto));
        Assert.Null(DimensionMapper.ExtractTagIds(new WyscoutEventDto { Id = 2, Tags = null }));
    }

    // ---------- event mapping ----------

    [Fact]
    public void ToFactMatchEvent_maps_payload_and_takes_resolved_fks()
    {
        var dto = SamplePassEvent();

        var fact = DimensionMapper.ToFactMatchEvent(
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
        Assert.Equal(new[] { DimensionMapper.TagAccurate }, fact.Tags);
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

        var fact = DimensionMapper.ToFactMatchEvent(
            dto, matchId: 10, playerId: null, teamId: 42, eventTypeId: 6, subEventTypeId: null);

        Assert.Equal((short)6, fact.EventTypeId);
        Assert.Null(fact.SubEventTypeId);
        Assert.Null(fact.PlayerId);
        Assert.Null(fact.PosDestX);  // only one position
        Assert.Null(fact.IsAccurate);
        Assert.False(fact.IsGoal);
    }

}