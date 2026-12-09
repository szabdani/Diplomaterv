using MongoDB.Bson;
using MongoDB.Driver;

namespace DataProcessor.Model;

/// <summary>
/// Resolves a Claim-Check by fetching the full raw document from the raw-db MongoDB
/// Mirrors the connection conventions of the scraper's connections.py
/// </summary>
public class RawDocumentStore
{
    private readonly IMongoCollection<BsonDocument> _collection;

    public RawDocumentStore()
    {
        bool isDocker = File.Exists("/.dockerenv")
            || Environment.GetEnvironmentVariable("RUNNING_IN_DOCKER") == "true";

        string host = Environment.GetEnvironmentVariable("MONGO_HOST") ?? (isDocker ? "mongodb" : "localhost");
        string port = Environment.GetEnvironmentVariable("MONGO_PORT") ?? "27017";
        string user = Environment.GetEnvironmentVariable("MONGO_USER")
            ?? throw new InvalidOperationException("Missing MONGO_USER environment variable.");
        string password = Environment.GetEnvironmentVariable("MONGO_PASSWORD")
            ?? throw new InvalidOperationException("Missing MONGO_PASSWORD environment variable.");
        string dbName = Environment.GetEnvironmentVariable("MONGO_DB_NAME") ?? "football_raw_db";
        string collectionName = Environment.GetEnvironmentVariable("MONGO_COLLECTION_NAME") ?? "raw_payloads";

        string uri = $"mongodb://{user}:{password}@{host}:{port}/?authSource=admin";
        var client = new MongoClient(uri);
        _collection = client.GetDatabase(dbName).GetCollection<BsonDocument>(collectionName);
    }

    /// <summary>
    /// Fetch a raw document by its _id (the Claim-Check document_id)
    /// </summary>
    public async Task<BsonDocument?> GetByIdAsync(string documentId, CancellationToken ct)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("_id", documentId);
        return await _collection.Find(filter).FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Fetch all raw documents for one (source, entity_type), sorted by _id for a stable order.
    /// Used by focused replay tools that reprocess a single source straight from the raw store, without going through RabbitMQ.
    /// </summary>
    public async Task<List<BsonDocument>> FindBySourceAsync(string source, string entityType, CancellationToken ct)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("source", source)
                   & Builders<BsonDocument>.Filter.Eq("entity_type", entityType);
        return await _collection.Find(filter).Sort(Builders<BsonDocument>.Sort.Ascending("_id")).ToListAsync(ct);
    }
}
