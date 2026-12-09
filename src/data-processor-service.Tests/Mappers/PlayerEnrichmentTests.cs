using DataProcessor.Model;
using DataProcessor.Processing;
using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Transfermarkt player enrichment
/// </summary>
public class PlayerEnrichmentTests
{
    // ---------- enrichment ----------

    [Fact]
    public void Enrich_fills_only_null_fields_and_sets_tm_id()
    {
        var player = new DimPlayer
        {
            PlayerId = 1,
            WyPlayerId = 100,
            FullName = "Roman Weidenfeller",
            ShortName = "R. Weidenfeller",
            DateOfBirth = new DateOnly(1980, 8, 6),
            Nationality = null,
            Foot = null,
            HeightCm = null,
            TmPlayerId = null,
        };

        var dto = new TransfermarktPlayerDto
        {
            TmPlayerId = "26",
            PlayerName = "Roman Weidenfeller",
            Profile = new TmProfile
            {
                DateOfBirth = "1980-08-06",
                Height = 190,
                Foot = "left",
                Citizenship = new List<string> { "Germany" },
            },
        };

        var changed = PlayerEnrichment.Enrich(player, dto);

        Assert.True(changed);
        Assert.Equal("26", player.TmPlayerId);
        Assert.Equal("Germany", player.Nationality);
        Assert.Equal("left", player.Foot);
        Assert.Equal(190, player.HeightCm);
    }

    [Fact]
    public void Enrich_does_not_overwrite_existing_wyscout_values()
    {
        var player = new DimPlayer
        {
            PlayerId = 1,
            FullName = "Harun Tekin",
            ShortName = "H. Tekin",
            DateOfBirth = new DateOnly(1989, 6, 17),
            Nationality = "Turkey",
            Foot = "right",
            HeightCm = 187,
            TmPlayerId = null,
        };

        var dto = new TransfermarktPlayerDto
        {
            TmPlayerId = "999",
            PlayerName = "Harun Tekin",
            Profile = new TmProfile
            {
                DateOfBirth = "1989-06-17",
                Height = 999,
                Foot = "left",
                Citizenship = new List<string> { "Germany" },
            },
        };

        PlayerEnrichment.Enrich(player, dto);

        Assert.Equal("999", player.TmPlayerId);
        Assert.Equal("Turkey", player.Nationality);
        Assert.Equal("right", player.Foot);
        Assert.Equal(187, player.HeightCm);
    }
}