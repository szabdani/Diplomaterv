using System.Text.Json.Serialization;

namespace DataProcessor.Model;

/// <summary>
/// The lightweight Claim-Check notification published to RabbitMQ by the Python scraper-service
/// The worker uses document_id to fetch the raw document from MongoDB
/// Mirrors the claim_check_msg schema published in src/scraper-service/main.py (save_and_publish_claim_check)
/// </summary>
public class ClaimCheckMessage
{
    [JsonPropertyName("document_id")]
    public string DocumentId { get; set; } = null!;

    [JsonPropertyName("source")]
    public string Source { get; set; } = null!;

    [JsonPropertyName("entity_type")]
    public string EntityType { get; set; } = null!;

    [JsonPropertyName("unique_key")]
    public string UniqueKey { get; set; } = null!;

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }
}