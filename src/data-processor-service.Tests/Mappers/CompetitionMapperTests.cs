using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout dim_competition to DTO mapping
/// </summary>
public class CompetitionMapperTests
{
    [Theory]
    [InlineData("club", true)]
    [InlineData("Club", true)]   // case-insensitive
    [InlineData("national", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Competition_IsInScope_only_for_club_type(string? type, bool expected)
    {
        var dto = new WyscoutCompetitionDto { WyId = 1, Name = "x", Type = type };
        Assert.Equal(expected, CompetitionMapper.IsInScope(dto));
    }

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

        var dim = CompetitionMapper.ToDimCompetition(dto);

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

        var dim = CompetitionMapper.ToDimCompetition(dto);

        Assert.Equal(7, dim.WyCompetitionId);
        Assert.Equal(string.Empty, dim.Name);
        Assert.Equal(string.Empty, dim.Country);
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

        var dim = CompetitionMapper.ToDimCompetition(dto);

        Assert.Equal("México", dim.Country);
    }
}