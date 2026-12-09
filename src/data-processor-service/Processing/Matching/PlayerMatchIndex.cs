using DataProcessor.Model;
using Microsoft.EntityFrameworkCore;

namespace DataProcessor.Processing.Matching;

/// <summary>
/// Builds and caches the Wyscout player matcher once
/// The rest of the TM ETL can use this to resolve TM players to dwh player ids
/// </summary>
public sealed class PlayerMatchIndex
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private WyscoutPlayerMatcher? _matcher;

    public PlayerMatchIndex(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task<WyscoutPlayerMatcher> GetAsync(CancellationToken ct)
    {
        if (_matcher is not null)
            return _matcher;

        await _lock.WaitAsync(ct);
        try
        {
            if (_matcher is not null)
                return _matcher;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FootballDwhContext>();

            var candidates = await db.Players
                .AsNoTracking()
                .Select(p => new PlayerCandidate(p.PlayerId, p.FullName, p.ShortName, p.DateOfBirth))
                .ToListAsync(ct);

            _matcher = new WyscoutPlayerMatcher(candidates);
            return _matcher;
        }
        finally
        {
            _lock.Release();
        }
    }

    private sealed record PlayerCandidate(
        int PlayerId, string FullName, string? ShortName, DateOnly? DateOfBirth) : IPlayerMatchCandidate;
}