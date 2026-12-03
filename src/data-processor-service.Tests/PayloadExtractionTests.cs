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
    /// <summary>Builds a document like the scraper's: { _id, source, entity_type, payload: { items: [...] } }.</summary>
    private static BsonDocument WrapItems(BsonArray items) => new()
    {
        { "_id", "wyscout:competitions:competitions" },
        { "source", "wyscout" },
        { "entity_type", "competitions" },
        { "payload", new BsonDocument { { "items", items } } },
    };

    [Fact]
    public void ExtractItems_reads_competitions_from_payload_items()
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

        var dtos = ClaimCheckProcessor.ExtractItems<WyscoutCompetitionDto>(doc);

        Assert.Equal(3, dtos.Count);
        Assert.Equal(524, dtos[0].WyId);
        Assert.Equal("Italian first division", dtos[0].Name);
        Assert.Equal("Italy", dtos[0].Area?.Name);
        Assert.Equal("club", dtos[0].Type);
    }

    [Fact]
    public void ExtractItems_reads_teams_with_officialName()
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

        var dtos = ClaimCheckProcessor.ExtractItems<WyscoutTeamDto>(doc);

        Assert.Single(dtos);
        Assert.Equal("FC Internazionale Milano", dtos[0].OfficialName);
        Assert.Equal("Internazionale", dtos[0].Name);
    }

    [Fact]
    public void ExtractItems_returns_empty_when_payload_missing()
    {
        var doc = new BsonDocument { { "_id", "x" }, { "source", "wyscout" } };
        Assert.Empty(ClaimCheckProcessor.ExtractItems<WyscoutCompetitionDto>(doc));
    }

    [Fact]
    public void ExtractItems_returns_empty_when_items_missing()
    {
        var doc = new BsonDocument { { "payload", new BsonDocument { { "notItems", new BsonArray() } } } };
        Assert.Empty(ClaimCheckProcessor.ExtractItems<WyscoutCompetitionDto>(doc));
    }
}
