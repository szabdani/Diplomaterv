using System.Text.Json;
using DataProcessor.Model;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using Microsoft.Extensions.Logging;

namespace DataProcessor.Processing;

/// <summary>
/// Turns a resolved MongoDB raw document into warehouse rows
/// Dispatches on the (source, entity_type) pair and, parses the raw payload, 
/// maps it with DimensionMapper, and upserts it into the dwh via EF Core
///
/// Upserts are keyed on the Wyscout natural key (wy_*_id), so re-running the
/// scraper or re-processing a message is idempotent
/// </summary>
public class ClaimCheckProcessor
{
    private readonly FootballDwhContext _db;
    private readonly ILogger<ClaimCheckProcessor> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public ClaimCheckProcessor(FootballDwhContext db, ILogger<ClaimCheckProcessor> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Processes one resolved raw document
    /// Returns the number of dimension rows inserted or updated
    /// </summary>
    public async Task<int> ProcessAsync(string source, string entityType, BsonDocument rawDocument, CancellationToken ct)
    {
        // The scraper stores the Wyscout arrays under payload.items.
        return (source, entityType) switch
        {
            ("wyscout", "competitions") => await UpsertCompetitionsAsync(rawDocument, ct),
            ("wyscout", "teams")        => await UpsertTeamsAsync(rawDocument, ct),
            _ => 0, // other sources/entities handled in later ETL steps
        };
    }

    // =====================================================================
    // Payload extraction
    // =====================================================================

    /// <summary>
    /// Pulls the raw Wyscout array out of payload.items and deserializes it intothe given DTO list
    /// Returns an empty list if the payload is missing/shaped unexpectedly
    /// </summary>
    internal static List<T> ExtractItems<T>(BsonDocument rawDocument)
    {
        var payload = rawDocument.GetValue("payload", BsonNull.Value);
        if (payload is not BsonDocument payloadDoc)
            return new List<T>();

        var items = payloadDoc.GetValue("items", BsonNull.Value);
        if (items is not BsonArray)
            return new List<T>();

        // Round-trip through JSON so we reuse the System.Text.Json attribute mapping
        // on the DTOs rather than hand-reading BSON field by field.
        string json = items.ToJson();
        return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? new List<T>();
    }

    // =====================================================================
    // dim_competition
    // =====================================================================

    private async Task<int> UpsertCompetitionsAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractItems<WyscoutCompetitionDto>(rawDocument);
        int affected = 0;

        foreach (var dto in dtos)
        {
            // Drop international competitions
            if (!DimensionMapper.IsInScope(dto))
                continue; 

            var mapped = DimensionMapper.ToDimCompetition(dto);
            var existing = await _db.Competitions
                .FirstOrDefaultAsync(c => c.WyCompetitionId == mapped.WyCompetitionId, ct);

            if (existing is null)
            {
                _db.Competitions.Add(mapped);
            }
            else
            {
                existing.Name = mapped.Name;
                existing.Country = mapped.Country;
            }
            affected++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("dim_competition: upserted {Count} club competitions", affected);
        return affected;
    }

    // =====================================================================
    // dim_team
    // =====================================================================

    private async Task<int> UpsertTeamsAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractItems<WyscoutTeamDto>(rawDocument);
        int affected = 0;

        foreach (var dto in dtos)
        {
            // Drop national teams
            if (!DimensionMapper.IsInScope(dto))
                continue;

            var mapped = DimensionMapper.ToDimTeam(dto);
            var existing = await _db.Teams
                .FirstOrDefaultAsync(t => t.WyTeamId == mapped.WyTeamId, ct);

            if (existing is null)
            {
                _db.Teams.Add(mapped);
            }
            else
            {
                existing.OfficialName = mapped.OfficialName;
                existing.ShortName = mapped.ShortName;
            }
            affected++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("dim_team: upserted {Count} clubs", affected);
        return affected;
    }
}
