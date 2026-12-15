using System.Text.Json;
using DataProcessor.Model;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using DataProcessor.Processing.Mappers;
using DataProcessor.Processing.Matching;

namespace DataProcessor.Processing;

/// <summary>
/// Turns a resolved MongoDB raw document into warehouse rows
/// Dispatches on the (source, entity_type) pair and, parses the raw payload, 
/// maps it with each Mapper, and upserts it into the dwh via EF Core
///
/// Upserts are keyed on the Wyscout natural key (wy_*_id), so re-running the
/// scraper or re-processing a message is idempotent
/// </summary>
public class ClaimCheckProcessor
{
    private readonly FootballDwhContext _db;
    private readonly ILogger<ClaimCheckProcessor> _logger;
    private readonly PlayerMatchIndex _playerMatchIndex;
    private readonly CapologyClubIndex _clubMatchIndex;

    private readonly PlayerMatchCache _playerMatchCache;


    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public ClaimCheckProcessor(
        FootballDwhContext db,
        ILogger<ClaimCheckProcessor> logger,
        PlayerMatchCache playerMatchCache,
        PlayerMatchIndex PlayerMatchIndex,
        CapologyClubIndex CapologyClubIndex)
    {
        _db = db;
        _logger = logger;
        _playerMatchCache = playerMatchCache;
        _playerMatchIndex = PlayerMatchIndex;
        _clubMatchIndex = CapologyClubIndex;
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
            ("wyscout", "competitions")  => await UpsertCompetitionsAsync(rawDocument, ct),
            ("wyscout", "teams")         => await UpsertTeamsAsync(rawDocument, ct),
            ("wyscout", "players_batch") => await UpsertPlayersAsync(rawDocument, ct),
            ("wyscout", "matches")       => await UpsertMatchesAsync(rawDocument, ct),
            ("wyscout", "match_events")  => await UpsertMatchEventsAsync(rawDocument, ct),
            ("transfermarkt", "player_details")  => await UpsertPlayerDetailsAsync(rawDocument, ct),
            ("capology", "club_salaries")        => await UpsertClubSalariesAsync(rawDocument, ct),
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
    internal static List<T> ExtractArray<T>(BsonDocument rawDocument, string arrayField)
    {
        var payload = rawDocument.GetValue("payload", BsonNull.Value);
        if (payload is not BsonDocument payloadDoc)
            return new List<T>();

        var items = payloadDoc.GetValue(arrayField, BsonNull.Value);
        if (items is not BsonArray)
            return new List<T>();

        // Round-trip through JSON so we reuse the System.Text.Json attribute mapping
        // on the DTOs rather than hand-reading BSON field by field.
        string json = items.ToJson();
        return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? new List<T>();
    }

    /// <summary>
    /// Deserializes the whole payload object into one DTO
    /// Transfermarkt data is stored as a single object, so this is used instead of ExtractArray
    /// Returns null if the payload is missing.
    /// </summary>
    internal static T? ExtractObject<T>(BsonDocument rawDocument)
    {
        var payload = rawDocument.GetValue("payload", BsonNull.Value);
        if (payload is not BsonDocument payloadDoc)
            return default;

        string json = payloadDoc.ToJson();
        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }


    // =====================================================================
    // Foreign key resolution
    // =====================================================================

    /// <summary>
    /// Returns the dim_position surrogate key for a Wyscout role
    /// </summary>
    private async Task<int?> ResolvePositionIdAsync(WyscoutRole? role, CancellationToken ct)
    {
        var mapped = PlayerMapper.ToDimPosition(role);
        if (mapped is null)
            return null;

        var existing = await _db.Positions
            .FirstOrDefaultAsync(p => p.WyPositionCode == mapped.WyPositionCode, ct);
        if (existing is not null)
            return existing.PositionId;

        _db.Positions.Add(mapped);
        // Flush so the identity key is generated and can be referenced by the player.
        await _db.SaveChangesAsync(ct);
        return mapped.PositionId;
    }

    /// <summary>
    /// Resolves a Wyscout team id to its dim_team surrogate key
    /// </summary>
    private async Task<int?> ResolveTeamIdAsync(int? wyTeamId, CancellationToken ct)
    {
        if (wyTeamId is null or 0)
            return null;

        var team = await _db.Teams
            .FirstOrDefaultAsync(t => t.WyTeamId == wyTeamId, ct);
        return team?.TeamId;
    }

    /// <summary>
    /// Resolves a Wyscout competition id to its dim_competition surrogate key
    /// </summary>
    private async Task<int?> ResolveCompetitionIdAsync(int wyCompetitionId, CancellationToken ct)
    {
        var competition = await _db.Competitions
            .FirstOrDefaultAsync(c => c.WyCompetitionId == wyCompetitionId, ct);
        return competition?.CompetitionId;
    }

    // =====================================================================
    // dim_competition
    // =====================================================================

    private async Task<int> UpsertCompetitionsAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractArray<WyscoutCompetitionDto>(rawDocument, "items");
        int affected = 0;

        foreach (var dto in dtos)
        {
            // Drop international competitions
            if (!CompetitionMapper.IsInScope(dto))
                continue; 

            var mapped = CompetitionMapper.ToDimCompetition(dto);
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
        _logger.LogDebug("dim_competition: upserted {Count} club competitions", affected);
        return affected;
    }

    // =====================================================================
    // dim_team
    // =====================================================================

    private async Task<int> UpsertTeamsAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractArray<WyscoutTeamDto>(rawDocument, "items");
        int affected = 0;

        foreach (var dto in dtos)
        {
            // Drop national teams
            if (!TeamMapper.IsInScope(dto))
                continue;

            var mapped = TeamMapper.ToDimTeam(dto);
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
        _logger.LogDebug("dim_team: upserted {Count} clubs", affected);
        return affected;
    }

    // =====================================================================
    // dim_player (+ dim_position)
    // =====================================================================

    private async Task<int> UpsertPlayersAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractArray<WyscoutPlayerDto>(rawDocument, "players");
        int affected = 0;

        foreach (var dto in dtos)
        {
            var mapped = PlayerMapper.ToDimPlayer(dto);

            // Resolve the coarse Wyscout position to a dim_position surrogate
            // Creates the four GK/DF/MD/FW rows the first time each is seen.
            mapped.PositionId = await ResolvePositionIdAsync(dto.Role, ct);

            // Resolve the player's current club id to a dim_team surrogate
            // Null when the player has no club or the club is out of scope
            mapped.CurrentTeamId = await ResolveTeamIdAsync(dto.CurrentTeamId, ct);

            var existing = await _db.Players
                .FirstOrDefaultAsync(p => p.WyPlayerId == mapped.WyPlayerId, ct);

            if (existing is null)
            {
                _db.Players.Add(mapped);
            }
            else
            {
                existing.FullName = mapped.FullName;
                existing.ShortName = mapped.ShortName;
                existing.DateOfBirth = mapped.DateOfBirth;
                existing.Nationality = mapped.Nationality;
                existing.Foot = mapped.Foot;
                existing.HeightCm = mapped.HeightCm;
                existing.WeightKg = mapped.WeightKg;
                existing.PositionId = mapped.PositionId;
                existing.CurrentTeamId = mapped.CurrentTeamId;
                // tm_player_id and cap_matched are owned by later enrichment steps
            }
            affected++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogDebug("dim_player: upserted {Count} players", affected);
        return affected;
    }

    // =====================================================================
    // dim_match
    // =====================================================================

    private async Task<int> UpsertMatchesAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractArray<WyscoutMatchDto>(rawDocument, "matches");
        int affected = 0;
        int skipped = 0;

        foreach (var dto in dtos)
        {
            // The match belongs to the dwh only if its competition was loaded (one of the five domestic leagues)
            var competitionId = await ResolveCompetitionIdAsync(dto.CompetitionId, ct);
            if (competitionId is null)
            {
                skipped++;
                continue;
            }

            var mapped = MatchMapper.ToDimMatch(dto);
            mapped.CompetitionId = competitionId;
            mapped.HomeTeamId = await ResolveTeamIdAsync(MatchMapper.WyTeamIdForSide(dto, "home"), ct);
            mapped.AwayTeamId = await ResolveTeamIdAsync(MatchMapper.WyTeamIdForSide(dto, "away"), ct);

            var existing = await _db.Matches
                .FirstOrDefaultAsync(m => m.WyMatchId == mapped.WyMatchId, ct);

            if (existing is null)
            {
                _db.Matches.Add(mapped);
            }
            else
            {
                existing.CompetitionId = mapped.CompetitionId;
                existing.HomeTeamId = mapped.HomeTeamId;
                existing.AwayTeamId = mapped.AwayTeamId;
                existing.MatchDate = mapped.MatchDate;
                existing.Gameweek = mapped.Gameweek;
                existing.HomeScore = mapped.HomeScore;
                existing.AwayScore = mapped.AwayScore;
            }
            affected++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogDebug(
            "dim_match: upserted {Count} league matches ({Skipped} out-of-scope matches skipped)",
            affected, skipped);
        return affected;
    }

    // =====================================================================
    // fact_match_event
    // =====================================================================
    private async Task<int> UpsertMatchEventsAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dtos = ExtractArray<WyscoutEventDto>(rawDocument, "events");
        if (dtos.Count == 0)
            return 0;

        // Every event in one claim-check belongs to the same match
        // Resolve that match once abd if it is not in the dwh skip the whole batch
        int wyMatchId = dtos[0].MatchId;
        var match = await _db.Matches.FirstOrDefaultAsync(m => m.WyMatchId == wyMatchId, ct);
        if (match is null)
        {
            _logger.LogDebug(
                "fact_match_event: skipped {Count} events for out-of-scope match wy_match_id={WyMatchId}",
                dtos.Count, wyMatchId);
            return 0;
        }

        // Load the small, bounded dimension maps once (10 event types, 35 sub-events)
        var eventTypeMap = await _db.EventTypes
            .ToDictionaryAsync(e => e.WyEventTypeId, e => e.EventTypeId, ct);
        var subEventTypeMap = await _db.SubEventTypes
            .ToDictionaryAsync(s => s.WySubEventTypeId, s => s.SubEventTypeId, ct);

        // Build player/team surrogate caches for only the ids present in this batch
        // One query each, so there is no per-event database round-trip
        var playerMap = await BuildPlayerMapAsync(dtos, ct);
        var teamMap = await BuildTeamMapAsync(dtos, ct);

        var rows = new List<FactMatchEvent>(dtos.Count);
        foreach (var dto in dtos)
        {
            short? eventTypeId = eventTypeMap.TryGetValue(dto.EventId, out var et) ? et : null;
            short? subEventTypeId = dto.SubEventId is int sid && subEventTypeMap.TryGetValue(sid, out var st)
                ? st
                : null;
            int? playerId = dto.PlayerId is int wp && playerMap.TryGetValue(wp, out var p) ? p : null;
            int? teamId = dto.TeamId is int wt && teamMap.TryGetValue(wt, out var t) ? t : null;

            rows.Add(MatchEventMapper.ToFactMatchEvent(
                dto, match.MatchId, playerId, teamId, eventTypeId, subEventTypeId));
        }

        // Idempotent reload: clear this match's events, then bulk insert
        // For ~2k rows per match this is far cheaper than a per-row upsert, and re-running
        // the scraper simply replaces the match's events rather than duplicating.
        await _db.MatchEvents.Where(e => e.MatchId == match.MatchId).ExecuteDeleteAsync(ct);
        _db.MatchEvents.AddRange(rows);
        await _db.SaveChangesAsync(ct);

        _logger.LogDebug(
            "fact_match_event: loaded {Count} events for match wy_match_id={WyMatchId}",
            rows.Count, wyMatchId);
        return rows.Count;
    }

    /// <summary>
    /// Maps the player WyIDs in this batch to their dim_player keys
    /// </summary>
    private async Task<Dictionary<int, int>> BuildPlayerMapAsync(List<WyscoutEventDto> dtos, CancellationToken ct)
    {
        var wyIds = dtos
            .Where(d => d.PlayerId is int)
            .Select(d => d.PlayerId!.Value)
            .Distinct()
            .ToList();

        if (wyIds.Count == 0)
            return new Dictionary<int, int>();

        return await _db.Players
            .Where(p => p.WyPlayerId != null && wyIds.Contains(p.WyPlayerId.Value))
            .ToDictionaryAsync(p => p.WyPlayerId!.Value, p => p.PlayerId, ct);
    }

    /// <summary>
    /// Maps the team WyIDs in this batch to their dim_team keys
    /// </summary>
    private async Task<Dictionary<int, int>> BuildTeamMapAsync(List<WyscoutEventDto> dtos, CancellationToken ct)
    {
        var wyIds = dtos
            .Where(d => d.TeamId is int)
            .Select(d => d.TeamId!.Value)
            .Distinct()
            .ToList();

        if (wyIds.Count == 0)
            return new Dictionary<int, int>();

        return await _db.Teams
            .Where(t => t.WyTeamId != null && wyIds.Contains(t.WyTeamId.Value))
            .ToDictionaryAsync(t => t.WyTeamId!.Value, t => t.TeamId, ct);
    }

    // =====================================================================
    // Transfermarkt enrichment + facts (market value, transfers, injuries)
    // =====================================================================
    private async Task<int> UpsertPlayerDetailsAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dto = ExtractObject<TransfermarktPlayerDto>(rawDocument);
        if (dto is null)
            return 0;

        // Resolve the TM player to a dim_player by name + date of birth
        // Players not in Wyscout are out of scope, so skip them rather than creating a new dim_player row
        var matcher = await _playerMatchIndex.GetAsync(ct);
        var dob = TransfermarktDates.ParseDate(dto.Profile?.DateOfBirth);
        var match = await _playerMatchCache.GetOrComputeAsync(dto.TmPlayerId, matcher, dto.PlayerName, dob, ct);
        
        if (match is null)
        {
            _logger.LogDebug("transfermarkt/player_details: no Wyscout match for '{Name}' (tm_id={TmId})",
                dto.PlayerName, dto.TmPlayerId);
            return 0;
        }

        int playerId = match.PlayerId;

        // Enrich the player's null fields from the richer TM profile and set tm_player_id
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId, ct);
        if (player is null)
            return 0;

        // Guard the unique tm_player_id link before enriching
        // Two TM records can resolve to the same Wyscout player (name+DOB is not a perfect key),
        // or a tm_player_id can already belong to a different dim_player from an earlier message.
        // Skip the whole record when the link cannot be made cleanly, so one ambiguous match does not abort the batch.
        if (!string.IsNullOrWhiteSpace(dto.TmPlayerId))
        {
            // This player already linked to a different TM id:
            // Keep the first TM record match, skip this one
            if (!string.IsNullOrWhiteSpace(player.TmPlayerId) && player.TmPlayerId != dto.TmPlayerId)
            {
                _logger.LogWarning(
                    "transfermarkt/player_details: player {PlayerId} already linked to tm_id={Existing}; " +
                    "'{Name}' (tm_id={TmId}) also matched here. Skipping to protect the unique link.",
                    playerId, player.TmPlayerId, dto.PlayerName, dto.TmPlayerId);
                return 0;
            }

            // This TM id is already held by a different player row: 
            // The matcher sent two players to overlapping ids
            // Skip rather than collide
            bool takenByAnother = await _db.Players
                .AnyAsync(p => p.TmPlayerId == dto.TmPlayerId && p.PlayerId != playerId, ct);
            if (takenByAnother)
            {
                _logger.LogWarning(
                    "transfermarkt/player_details: tm_id={TmId} ('{Name}') already assigned to another " +
                    "player; skipping to protect the unique link (would-be player {PlayerId}).",
                    dto.TmPlayerId, dto.PlayerName, playerId);
                return 0;
            }
        }

        // Enrich the player's null fields from the richer TM profile and set tm_player_id.
        PlayerEnrichment.Enrich(player, dto);

        // Build the in-scope fact rows
        var marketValues = MarketValueMapper.ToFactMarketValues(playerId, dto);
        var transfers = TransferMapper.ToFactTransfers(playerId, dto);
        var injuries = InjuryMapper.ToFactInjuries(playerId, dto);

        // Idempotent reload: clear this player's TM facts, then insert the current set
        await _db.MarketValues.Where(f => f.PlayerId == playerId).ExecuteDeleteAsync(ct);
        await _db.Transfers.Where(f => f.PlayerId == playerId).ExecuteDeleteAsync(ct);
        await _db.Injuries.Where(f => f.PlayerId == playerId).ExecuteDeleteAsync(ct);

        _db.MarketValues.AddRange(marketValues);
        _db.Transfers.AddRange(transfers);
        _db.Injuries.AddRange(injuries);

        await _db.SaveChangesAsync(ct);

        int affected = marketValues.Count + transfers.Count + injuries.Count;
        _logger.LogDebug(
            "transfermarkt/player_details: enriched player {PlayerId} ({Method}), " +
            "{Mv} market values, {Tr} transfers, {Inj} injuries",
            playerId, match.Method, marketValues.Count, transfers.Count, injuries.Count);
        return affected;
    }

    // =====================================================================
    // Capology enrichment + fact (fact_player_salary)
    // =====================================================================
    private async Task<int> UpsertClubSalariesAsync(BsonDocument rawDocument, CancellationToken ct)
    {
        var dto = ExtractObject<CapologyClubDto>(rawDocument);
        if (dto is null || dto.Salaries is null || dto.Salaries.Count == 0)
            return 0;

        // Resolve the Capology club slug to a dim_team by name similarity
        // A club that does not clear the strict bar is skipped and reported,
        // so its best candidate can be turned into an alias
        var clubMatcher = await _clubMatchIndex.GetAsync(ct);
        var clubMatch = clubMatcher.Match(dto.Club);
        if (clubMatch is null)
        {
            var closest = clubMatcher.ClosestCandidate(dto.Club);
            _logger.LogDebug(
                "capology/club_salaries: no team match for club slug '{Slug}' (league {League}).\n" +
                "closest candidate team_id={TeamId} ratio={Ratio}.",
                dto.Club, dto.League, closest?.TeamId, closest?.Ratio);
            return 0;
        }

        int teamId = clubMatch.TeamId;
        string seasonLabel = CapologyText.NormaliseSeasonLabel(dto.Season);

        // Store the Capology -> dim_team link so the slug is queryable later
        var team = await _db.Teams.FirstOrDefaultAsync(t => t.TeamId == teamId, ct);
        if (team is not null && string.IsNullOrWhiteSpace(team.CapClubSlug) && !string.IsNullOrWhiteSpace(dto.Club))
            team.CapClubSlug = dto.Club;

        // Match each squad player's name globally against dim_player
        var playerMatcher = await _playerMatchIndex.GetAsync(ct);

        var rows = new List<FactPlayerSalary>();
        var usedPlayerIds = new HashSet<int>();
        int unmatched = 0;

        foreach (var salary in dto.Salaries)
        {
            var match = playerMatcher.Match(salary.Player, null);
            if (match is null)
            {
                unmatched++;
                _logger.LogDebug(
                    "capology/club_salaries: no player match for '{Player}' at club '{Slug}'",
                    salary.Player, dto.Club);
                continue;
            }

            // A fact_player_salary row is unique on (player_id, season_label)
            // If two Capology names collapse to the same player in one club payload,
            // keep the first and skip the rest to avoid a duplicate-key insert.
            if (!usedPlayerIds.Add(match.PlayerId))
            {
                _logger.LogDebug(
                    "capology/club_salaries: player {PlayerId} already matched in this club; " +
                    "skipping duplicate row for '{Player}'",
                    match.PlayerId, salary.Player);
                continue;
            }

            rows.Add(SalaryMapper.ToFactPlayerSalary(match.PlayerId, teamId, seasonLabel, salary));

            // Flag the player as CapMatched only when the salary fact link is added
            var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == match.PlayerId, ct);
            if (player is not null && !player.CapMatched)
                player.CapMatched = true;
        }

        // Idempotent reload keyed on the unique index (player_id, season_label):
        var playerIds = rows.Select(r => r.PlayerId).ToList();
        if (playerIds.Count > 0)
        {
            await _db.PlayerSalaries
                .Where(s => playerIds.Contains(s.PlayerId) && s.SeasonLabel == seasonLabel)
                .ExecuteDeleteAsync(ct);
        }

        _db.PlayerSalaries.AddRange(rows);
        await _db.SaveChangesAsync(ct);

        _logger.LogDebug(
            "capology/club_salaries: club '{Slug}' -> team {TeamId} ({Method}), " +
            "{Matched} salaries loaded, {Unmatched} players unmatched",
            dto.Club, teamId, clubMatch.Method, rows.Count, unmatched);
        return rows.Count;
    }
}
