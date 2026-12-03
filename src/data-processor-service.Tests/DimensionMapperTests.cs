using DataProcessor.Processing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout -> dimension mapping. No database involved:
/// these assert the field mapping and the competition-scope (club vs national)
/// filter in isolation.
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
}
