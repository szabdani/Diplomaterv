using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout dim_position to DTO mapping
/// </summary>
public class PositionMapperTests
{
    [Fact]
    public void ToDimPosition_maps_code_name_and_coarse_group()
    {
        var role = new WyscoutRole { Code2 = "GK", Code3 = "GKP", Name = "Goalkeeper" };

        var dim = PlayerMapper.ToDimPosition(role);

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
        Assert.Null(PlayerMapper.ToDimPosition(role));
    }

    [Fact]
    public void ToDimPosition_returns_null_for_null_role()
    {
        Assert.Null(PlayerMapper.ToDimPosition(null));
    }
}