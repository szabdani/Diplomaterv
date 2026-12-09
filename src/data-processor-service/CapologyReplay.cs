using DataProcessor.Model;
using DataProcessor.Processing;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

namespace DataProcessor;

/// <summary>
/// Focused replay tool for the Capology club-salary slice.
/// Instead of draining the  whole RabbitMQ queue, this reads the Capology documents straight from the raw-db MongoDB 
/// to test the club/player matching and salary mapping logic in isolation.
/// </summary>
public static class CapologyReplay
{
    public static async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        var logger = services.GetRequiredService<ILogger<Worker>>();
        var rawStore = new RawDocumentStore();

        logger.LogInformation("[CAPOLOGY REPLAY] Loading capology/club_salaries documents from raw-db...");
        var docs = await rawStore.FindBySourceAsync("capology", "club_salaries", ct);
        logger.LogInformation("[CAPOLOGY REPLAY] Found {Count} club documents.", docs.Count);

        int clubsProcessed = 0;
        int clubsWithRows = 0;
        int clubsNoRows = 0;
        long totalRows = 0;

        foreach (var doc in docs)
        {
            if (ct.IsCancellationRequested)
                break;

            // Each document carries its own source/entity_type
            // Read them back so the dispatch matches exactly what the Worker would do
            string source = doc.GetValue("source", "capology").AsString;
            string entityType = doc.GetValue("entity_type", "club_salaries").AsString;
            string docId = doc.GetValue("_id", BsonString.Empty).AsString;

            using var scope = services.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<ClaimCheckProcessor>();

            int rows;
            try
            {
                rows = await processor.ProcessAsync(source, entityType, doc, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[CAPOLOGY REPLAY] Failed on {DocId}", docId);
                continue;
            }

            clubsProcessed++;
            totalRows += rows;
            if (rows > 0)
            {
                clubsWithRows++;
                logger.LogInformation("[CAPOLOGY REPLAY] {DocId}: {Rows} salary rows.", docId, rows);
            }
            else
            {
                clubsNoRows++;
                logger.LogWarning("[CAPOLOGY REPLAY] {DocId}: 0 rows (club unmatched or empty).", docId);
            }
        }

        // Pull the resulting warehouse state so the outcome is visible in one place.
        using (var scope = services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FootballDwhContext>();
            int salaryRows = await db.PlayerSalaries.CountAsync(ct);
            int capMatched = await db.Players.CountAsync(p => p.CapMatched, ct);
            int clubsLinked = await db.Teams.CountAsync(t => t.CapClubSlug != null, ct);
            int totalTeams = await db.Teams.CountAsync(ct);

            logger.LogInformation(
                "\n========================================================\n" +
                "[CAPOLOGY REPLAY SUMMARY]\n" +
                "========================================================\n" +
                "  Club docs processed : {Processed}\n" +
                "  Clubs with salaries : {WithRows}\n" +
                "  Clubs with 0 rows   : {NoRows}\n" +
                "  Salary rows written : {TotalRows}\n" +
                "--------------------------------------------------------\n" +
                "  dwh fact_player_salary : {SalaryRows}\n" +
                "  dim_player cap_matched : {CapMatched}\n" +
                "  dim_team cap linked    : {ClubsLinked} / {TotalTeams}\n" +
                "========================================================",
                clubsProcessed, clubsWithRows, clubsNoRows, totalRows,
                salaryRows, capMatched, clubsLinked, totalTeams);
        }
    }
}
