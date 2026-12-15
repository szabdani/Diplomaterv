using DataProcessor.Model;
using DataProcessor.Processing;
using DataProcessor.Processing.Matching;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

namespace DataProcessor;

/// <summary>
/// Focused replay tool for the entity-matching slices, built to make the Redis
/// player/club match cache fast to verify and demo.
/// This tool replays only:
/// - Wyscout dimension docs (competitions, teams, players_batch, matches) that populate dim_player / dim_team
/// - Transfermarkt player_details to invoke PlayerMatcher and populate dim_player.tm_player_id
/// - And/or Capology club_salaries to invoke CapologyClubMatcher and populate dim_team.cap_club_slug
///
/// Modes:
///   "player-match-only" -> prerequisites + transfermarkt/player_details (player matcher)
///   "team-match-only"   -> prerequisites + capology/club_salaries      (club matcher)
///   "match-only"        -> prerequisites + both of the above
/// </summary>
public static class MatchReplay
{
    public enum Mode { Player, Team, Both }

    // Lightweight Wyscout dimension feeds, in dependency order.
    // These must run before matching so dim_player / dim_team exist for the matcher indexes.
    private static readonly (string Source, string EntityType)[] Prerequisites =
    {
        ("wyscout", "competitions"),
        ("wyscout", "teams"),
        ("wyscout", "players_batch"),
        ("wyscout", "matches"),
    };

    public static async Task RunAsync(IServiceProvider services, Mode mode, CancellationToken ct)
    {
        var logger = services.GetRequiredService<ILogger<Worker>>();
        var rawStore = new RawDocumentStore();

        logger.LogInformation("[MATCH REPLAY] Mode: {Mode}.", mode);

        // Prerequisites populate the dimensions the matchers index against
        foreach (var (source, entityType) in Prerequisites)
            await ReplaySliceAsync(services, rawStore, logger, source, entityType, ct);

        // The matching slices under test
        if (mode is Mode.Player or Mode.Both)
            await ReplaySliceAsync(services, rawStore, logger, "transfermarkt", "player_details", ct);

        if (mode is Mode.Team or Mode.Both)
            await ReplaySliceAsync(services, rawStore, logger, "capology", "club_salaries", ct);

        await LogSummaryAsync(services, logger, mode, ct);
    }

    /// <summary>
    /// Replays every raw document for one (source, entity_type) straight from MongoDB,
    /// exactly as the Worker would dispatch it, without touching RabbitMQ.
    /// </summary>
    private static async Task ReplaySliceAsync(
        IServiceProvider services,
        RawDocumentStore rawStore,
        ILogger logger,
        string source,
        string entityType,
        CancellationToken ct)
    {
        var docs = await rawStore.FindBySourceAsync(source, entityType, ct);
        logger.LogInformation("[MATCH REPLAY] {Source}/{Entity}: {Count} documents.",
            source, entityType, docs.Count);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        int processed = 0;
        long totalRows = 0;

        foreach (var doc in docs)
        {
            if (ct.IsCancellationRequested)
                break;

            string docId = doc.GetValue("_id", BsonString.Empty).AsString;

            using var scope = services.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<ClaimCheckProcessor>();

            try
            {
                totalRows += await processor.ProcessAsync(source, entityType, doc, ct);
                processed++;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[MATCH REPLAY] Failed on {DocId}", docId);
            }
        }

        sw.Stop();

        logger.LogInformation("[MATCH REPLAY] {Source}/{Entity}: processed {Processed} docs, {Rows} rows in {Elapsed} ms.",
            source, entityType, processed, totalRows, sw.ElapsedMilliseconds);
    }

    private static async Task LogSummaryAsync(
        IServiceProvider services, ILogger logger, Mode mode, CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FootballDwhContext>();

         // Player-match cache stats
        (long Hits, long Misses) cacheStats = (0, 0);
        if (mode is Mode.Player or Mode.Both)
            cacheStats = services.GetRequiredService<PlayerMatchCache>().Stats;

        int totalPlayers = await db.Players.CountAsync(ct);
        int tmMatched    = await db.Players.CountAsync(p => p.TmPlayerId != null, ct);
        int capMatched   = await db.Players.CountAsync(p => p.CapMatched, ct);
        int clubsLinked  = await db.Teams.CountAsync(t => t.CapClubSlug != null, ct);
        int totalTeams   = await db.Teams.CountAsync(ct);
        int salaryRows   = await db.PlayerSalaries.CountAsync(ct);

        logger.LogInformation(
            "\n========================================================\n" +
            "[MATCH REPLAY SUMMARY] Mode: {Mode}\n" +
            "========================================================\n" +
            "  dim_player total        : {TotalPlayers}\n" +
            "  dim_player tm_matched   : {TmMatched}   (player matcher)\n" +
            "  dim_player cap_matched  : {CapMatched}   (club -> player via salaries)\n" +
            "  dim_team cap linked     : {ClubsLinked} / {TotalTeams}   (club matcher)\n" +
            "  fact_player_salary rows : {SalaryRows}\n" +
            "--------------------------------------------------------\n" +
            "  player cache hits       :  {Hits}\n" +
            "  player cache misses     :  {Misses}\n" +
            "========================================================",
            mode, totalPlayers, tmMatched, capMatched, clubsLinked, totalTeams, salaryRows, cacheStats.Hits, cacheStats.Misses);
    }
}
