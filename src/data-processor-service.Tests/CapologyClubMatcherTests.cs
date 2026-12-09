using DataProcessor.Processing.Matching;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Tests the Capology club-slug -> Wyscout team matcher
/// The matcher must resolve a Capology club slug to a dwh team id
/// </summary>
public class CapologyClubMatcherTests
{
    private sealed record FakeTeam(int TeamId, string OfficialName, string? ShortName) : IClubMatchCandidate;

    private static CapologyClubMatcher BuildIndex() => new(new IClubMatchCandidate[]
    {
        new FakeTeam(1, "Arsenal FC", "Arsenal"),
        new FakeTeam(2, "Manchester City FC", "Manchester City"),
        new FakeTeam(3, "Juventus FC", "Juventus"),
        new FakeTeam(4, "FC Bayern München", "Bayern München"),
        new FakeTeam(5, "FC Internazionale Milano", "Internazionale"),
        new FakeTeam(6, "Paris Saint-Germain", "PSG"),
    });

    [Fact]
    public void Exact_short_name_matches()
    {
        var m = BuildIndex().Match("arsenal");
        Assert.NotNull(m);
        Assert.Equal(1, m!.TeamId);
    }

    [Fact]
    public void Hyphenated_slug_matches_multiword_name()
    {
        var m = BuildIndex().Match("manchester-city");
        Assert.NotNull(m);
        Assert.Equal(2, m!.TeamId);
    }

    [Fact]
    public void Accented_name_matches_through_normalization()
    {
        // "bayern-munich" vs "Bayern München" -> accents stripped, close enough.
        var m = BuildIndex().Match("bayern-munich");
        Assert.NotNull(m);
        Assert.Equal(4, m!.TeamId);
    }

    [Fact]
    public void Abbreviation_slug_matches_short_name()
    {
        var m = BuildIndex().Match("psg");
        Assert.NotNull(m);
        Assert.Equal(6, m!.TeamId);
    }

    [Fact]
    public void Unrelated_slug_returns_null_under_strict_threshold()
    {
        var m = BuildIndex().Match("spal");
        Assert.Null(m);
    }

    [Fact]
    public void Empty_or_null_slug_returns_null()
    {
        Assert.Null(BuildIndex().Match(null));
        Assert.Null(BuildIndex().Match("   "));
    }

    [Fact]
    public void ClosestCandidate_reports_best_guess_for_a_miss()
    {
        var closest = BuildIndex().ClosestCandidate("spal");
        Assert.NotNull(closest);
        // We only assert it returns a candidate and a ratio below the accept bar,
        // so the caller can log an actionable miss.
        Assert.True(closest!.Value.Ratio < 0.80);
    }
}