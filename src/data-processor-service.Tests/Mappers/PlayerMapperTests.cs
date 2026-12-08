using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Wyscout dim_player to DTO mapping
/// </summary>
public class PlayerMapperTests
{
   // ---------- full name composition ----------

    [Fact]
    public void ComposeFullName_joins_parts_and_skips_empty_middle()
    {
        var dto = new WyscoutPlayerDto { FirstName = "Harun", MiddleName = "", LastName = "Tekin" };
        Assert.Equal("Harun Tekin", PlayerMapper.ComposeFullName(dto));
    }

    [Fact]
    public void ComposeFullName_decodes_escaped_parts()
    {
        // As stored in the public Wyscout players.json.
        var dto = new WyscoutPlayerDto { FirstName = "Ibrahima", MiddleName = "", LastName = "Konat\\u00e9" };
        Assert.Equal("Ibrahima Konaté", PlayerMapper.ComposeFullName(dto));
    }

    [Fact]
    public void ComposeFullName_falls_back_to_shortName_when_no_parts()
    {
        var dto = new WyscoutPlayerDto { FirstName = "", MiddleName = "", LastName = "", ShortName = "C. Traor\\u00e9" };
        Assert.Equal("C. Traoré", PlayerMapper.ComposeFullName(dto));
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
        Assert.Equal(expected, PlayerMapper.NormaliseFoot(input));
    }

    [Fact]
    public void ParseBirthDate_parses_iso_date()
    {
        Assert.Equal(new DateOnly(1989, 6, 17), PlayerMapper.ParseBirthDate("1989-06-17"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-date")]
    public void ParseBirthDate_returns_null_for_bad_input(string? input)
    {
        Assert.Null(PlayerMapper.ParseBirthDate(input));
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

        var dim = PlayerMapper.ToDimPlayer(dto);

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
        Assert.Null(dim.TmPlayerId);
        Assert.False(dim.CapMatched);
    }

    [Fact]
    public void ToDimPlayer_treats_zero_height_as_null()
    {
        var dto = new WyscoutPlayerDto { WyId = 1, LastName = "x", Height = 0 };
        Assert.Null(PlayerMapper.ToDimPlayer(dto).HeightCm);
    }

    [Fact]
    public void ToDimPlayer_treats_zero_weight_as_null()
    {
        var dto = new WyscoutPlayerDto { WyId = 1, LastName = "x", Weight = 0 };
        Assert.Null(PlayerMapper.ToDimPlayer(dto).WeightKg);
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

        var dim = PlayerMapper.ToDimPlayer(dto);

        Assert.Equal("Kolbeinn Sigþórsson", dim.FullName);
        Assert.Equal("K. Sigþórsson", dim.ShortName);
        Assert.Equal("Iceland", dim.Nationality);
    }
}