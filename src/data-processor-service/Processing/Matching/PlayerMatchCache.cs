using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace DataProcessor.Processing.Matching;

/// <summary>
/// Persistent cache for Wyscout player-match results, backed by Redis
/// TM Player IDs are the keys. Results survive worker restarts
/// If Redis is unavailable the cache falls back to computing the match directly, so the ETL never fails on cache errors
/// </summary>
public sealed class PlayerMatchCache
{
    private const string KeyPrefix = "playermatch:tm:";

    // Keep entries for 30 days
    private static readonly TimeSpan Ttl = TimeSpan.FromDays(30);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly RedisConnection _redis;
    private readonly ILogger<PlayerMatchCache> _logger;

    private long _hits;
    private long _misses;

    public (long Hits, long Misses) Stats => (Interlocked.Read(ref _hits), Interlocked.Read(ref _misses));

    public PlayerMatchCache(RedisConnection redis, ILogger<PlayerMatchCache> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    // Stored shape
    // A null PlayerId means "computed, but no confident match"
    private sealed record CachedMatch(int? PlayerId, string? Method, double Confidence);

    /// <summary>
    /// Returns the match for a TM player, using Redis when possible
    /// On a miss, computes with the matcher, writes the result (hit or no-match) to Redis, and returns it.
    /// </summary>
    public async Task<PlayerMatch?> GetOrComputeAsync(
        string? tmPlayerId,
        WyscoutPlayerMatcher matcher,
        string? tmName,
        DateOnly? tmDob,
        CancellationToken ct)
    {
        // Without a stable key we cannot cache, so compute directly instead
        if (string.IsNullOrWhiteSpace(tmPlayerId))
            return matcher.Match(tmName, tmDob);

        string key = KeyPrefix + tmPlayerId;

        try
        {
            if (_redis.IsConnected)
            {
                RedisValue cached = await _redis.Db.StringGetAsync(key);
                if (cached.HasValue)
                {
                    var stored = JsonSerializer.Deserialize<CachedMatch>(cached.ToString()!, Json);
                    // Cache hit, return the stored match (even if it's null)
                    Interlocked.Increment(ref _hits);
                    return ToPlayerMatch(stored);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "WARNING: Redis read failed for {Key}. Computing without cache.", key);
        }

        // Cache miss, compute the match and store it in Redis for next time
        Interlocked.Increment(ref _misses);
        var match = matcher.Match(tmName, tmDob);

        // Write back the match result, even if it's null
        try
        {
            var toStore = new CachedMatch(match?.PlayerId, match?.Method, match?.Confidence ?? 0.0);
            string payload = JsonSerializer.Serialize(toStore, Json);
            await _redis.Db.StringSetAsync(key, payload, Ttl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "WARNING: Redis write failed for {Key}. Result not cached.", key);
        }

        return match;
    }

    private static PlayerMatch? ToPlayerMatch(CachedMatch? stored)
    {
        if (stored is null || stored.PlayerId is not int id)
            return null;
        return new PlayerMatch(id, stored.Method ?? "cached", stored.Confidence);
    }
}
