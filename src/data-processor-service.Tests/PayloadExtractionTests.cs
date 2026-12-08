using DataProcessor.Processing;
using MongoDB.Bson;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Tests that the processor correctly extracts the raw Wyscout array from the
/// MongoDB document shape the scraper produces (payload.items), and degrades
/// gracefully when the document is shaped unexpectedly (schema drift).
/// </summary>
public class PayloadExtractionTests
{
    /// <summary>
    /// Builds a document like the scraper's: { _id, source, entity_type, payload: { items: [...] } }
    /// </summary>
    private static BsonDocument WrapItems(BsonArray items) => new()
    {
        { "_id", "wyscout:competitions:competitions" },
        { "source", "wyscout" },
        { "entity_type", "competitions" },
        { "payload", new BsonDocument { { "items", items } } },
    };

    [Fact]
    public void ExtractArray_returns_empty_when_payload_missing()
    {
        var doc = new BsonDocument { { "_id", "x" }, { "source", "wyscout" } };
        Assert.Empty(ClaimCheckProcessor.ExtractArray<WyscoutCompetitionDto>(doc, "items"));
    }

    [Fact]
    public void ExtractArray_returns_empty_when_items_missing()
    {
        var doc = new BsonDocument { { "payload", new BsonDocument { { "notItems", new BsonArray() } } } };
        Assert.Empty(ClaimCheckProcessor.ExtractArray<WyscoutCompetitionDto>(doc, "items"));
    }

    // -----------------------------------------------------------------
    // dim_competition
    // -----------------------------------------------------------------

    [Fact]
    public void ExtractArrayreads_competitions_from_payload_items()
    {
        var doc = WrapItems(new BsonArray
        {
            new BsonDocument
            {
                { "wyId", 524 },
                { "name", "Italian first division" },
                { "area", new BsonDocument { { "id", "380" }, { "name", "Italy" }, { "alpha3code", "ITA" } } },
                { "type", "club" },
            },
            new BsonDocument
            {
                { "wyId", 364 },
                { "name", "English first division" },
                { "area", new BsonDocument { { "name", "England" } } },
                { "type", "club" },
            },
            new BsonDocument
            {
                { "name", "World Cup" },
                { "wyId", 28 },
                { "format", "International cup" },
                { "area", new BsonDocument { { "name", "" }, { "id", 0 }, { "alpha3code", "XWO" }, { "alpha2code", "" } } },
                { "type", "international" },
            }
        });

        var dtos = ClaimCheckProcessor.ExtractArray<WyscoutCompetitionDto>(doc, "items");

        Assert.Equal(3, dtos.Count);
        Assert.Equal(524, dtos[0].WyId);
        Assert.Equal("Italian first division", dtos[0].Name);
        Assert.Equal("Italy", dtos[0].Area?.Name);
        Assert.Equal("club", dtos[0].Type);
    }

    // -----------------------------------------------------------------
    // dim_team
    // -----------------------------------------------------------------


    [Fact]
    public void ExtractArray_reads_teams_with_officialName()
    {
        var doc = WrapItems(new BsonArray
        {
            new BsonDocument
            {
                { "wyId", 3157 },
                { "name", "Internazionale" },
                { "officialName", "FC Internazionale Milano" },
                { "type", "club" },
            },
        });

        var dtos = ClaimCheckProcessor.ExtractArray<WyscoutTeamDto>(doc, "items");

        Assert.Single(dtos);
        Assert.Equal("FC Internazionale Milano", dtos[0].OfficialName);
        Assert.Equal("Internazionale", dtos[0].Name);
    }

    // -----------------------------------------------------------------
    // dim_player (+ dim_position)
    // -----------------------------------------------------------------

    [Fact]
    public void ExtractArray_reads_players_from_payload_players()
    {
        // The scraper batches players.json under payload.players, not payload.items.
        var doc = new BsonDocument
        {
            { "_id", "wyscout:players_batch:players_batch_0" },
            { "source", "wyscout" },
            { "entity_type", "players_batch" },
            {
                "payload", new BsonDocument
                {
                    {
                        "players", new BsonArray
                        {
                            new BsonDocument
                            {
                                { "wyId", 32777 },
                                { "firstName", "Harun" },
                                { "middleName", "" },
                                { "lastName", "Tekin" },
                                { "shortName", "H. Tekin" },
                                { "birthDate", "1989-06-17" },
                                { "foot", "right" },
                                { "height", 187 },
                                { "weight", 78 },
                                { "role", new BsonDocument { { "code2", "GK" }, { "code3", "GKP" }, { "name", "Goalkeeper" } } },
                                { "passportArea", new BsonDocument { { "name", "Turkey" }, { "id", "792" } } },
                                { "currentTeamId", 4502 },
                            },
                        }
                    },
                }
            },
        };

        var dtos = ClaimCheckProcessor.ExtractArray<WyscoutPlayerDto>(doc, "players");

        Assert.Single(dtos);
        Assert.Equal(32777, dtos[0].WyId);
        Assert.Equal("Tekin", dtos[0].LastName);
        Assert.Equal("GK", dtos[0].Role?.Code2);
        Assert.Equal("Turkey", dtos[0].PassportArea?.Name);
        Assert.Equal(4502, dtos[0].CurrentTeamId);
    }

    // -----------------------------------------------------------------
    // dim_match
    // -----------------------------------------------------------------

    [Fact]
    public void ExtractArray_reads_matches_from_payload_matches()
    {
        // The scraper wraps each competition's matches under payload.matches, with
        // teamsData as a map keyed by stringified team id.
        var doc = new BsonDocument
        {
            { "_id", "wyscout:matches:matches_England" },
            { "source", "wyscout" },
            { "entity_type", "matches" },
            {
                "payload", new BsonDocument
                {
                    { "competition", "England" },
                    {
                        "matches", new BsonArray
                        {
                            new BsonDocument
                            {
                                { "wyId", 2500089 },
                                { "competitionId", 364 },
                                { "dateutc", "2018-05-13 14:00:00" },
                                { "gameweek", 38 },
                                {
                                    "teamsData", new BsonDocument
                                    {
                                        { "1646", new BsonDocument { { "teamId", 1646 }, { "side", "home" }, { "score", 1 } } },
                                        { "1659", new BsonDocument { { "teamId", 1659 }, { "side", "away" }, { "score", 2 } } },
                                    }
                                },
                            },
                        }
                    },
                }
            },
        };

        var dtos = ClaimCheckProcessor.ExtractArray<WyscoutMatchDto>(doc, "matches");

        Assert.Single(dtos);
        Assert.Equal(2500089, dtos[0].WyId);
        Assert.Equal(364, dtos[0].CompetitionId);
        Assert.Equal(38, dtos[0].Gameweek);
        Assert.Equal(1646, DimensionMapper.WyTeamIdForSide(dtos[0], "home"));
        Assert.Equal(1659, DimensionMapper.WyTeamIdForSide(dtos[0], "away"));
        Assert.Equal((short)1, DimensionMapper.ScoreForSide(dtos[0], "home"));
        Assert.Equal((short)2, DimensionMapper.ScoreForSide(dtos[0], "away"));
    }
}
