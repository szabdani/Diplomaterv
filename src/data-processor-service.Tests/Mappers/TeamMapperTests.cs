using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout dim_team to DTO mapping
/// </summary>
public class TeamMapperTests
{
    [Theory]
    [InlineData("club", true)]
    [InlineData("national", false)]
    [InlineData(null, false)]
    public void Team_IsInScope_only_for_club_type(string? type, bool expected)
    {
        var dto = new WyscoutTeamDto { WyId = 1, Name = "x", Type = type };
        Assert.Equal(expected, TeamMapper.IsInScope(dto));
    }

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

        var dim = TeamMapper.ToDimTeam(dto);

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

        var dim = TeamMapper.ToDimTeam(dto);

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
        Assert.Equal(expected, WyscoutText.DecodeWyscoutEscapes(input));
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

        var dim = TeamMapper.ToDimTeam(dto);

        Assert.Equal("Deportivo Alavés", dim.OfficialName);
        Assert.Equal("Deportivo Alavés", dim.ShortName);
    }
}