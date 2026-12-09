using DataProcessor.Model;
using Microsoft.EntityFrameworkCore;

namespace DataProcessor.Processing.Matching;

/// <summary>
/// Builds and caches the Capology club matcher once
/// The rest of the Capology ETL can use this to resolve Capology club slugs to dwh team ids
/// </summary>
public sealed class CapologyClubIndex
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private CapologyClubMatcher? _matcher;

    public CapologyClubIndex(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task<CapologyClubMatcher> GetAsync(CancellationToken ct)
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

            var candidates = await db.Teams
                .AsNoTracking()
                .Select(t => new TeamCandidate(t.TeamId, t.OfficialName, t.ShortName))
                .ToListAsync(ct);

            _matcher = new CapologyClubMatcher(candidates);
            return _matcher;
        }
        finally
        {
            _lock.Release();
        }
    }

    private sealed record TeamCandidate(
        int TeamId, string OfficialName, string? ShortName) : IClubMatchCandidate;
}
