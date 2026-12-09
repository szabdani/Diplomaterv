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

    // A realistic slice of dim_team, including the pairs that make matching hard:
    // longer official names than the slug, a shared "deportivo" prefix (Alavés vs
    // La Coruña), and language/translation differences.
    private static CapologyClubMatcher BuildIndex() => new(new IClubMatchCandidate[]
    {
        new FakeTeam(1, "Arsenal FC", "Arsenal"),
        new FakeTeam(2, "Manchester City FC", "Manchester City"),
        new FakeTeam(3, "Leicester City FC", "Leicester City"),
        new FakeTeam(4, "Newcastle United FC", "Newcastle United"),
        new FakeTeam(5, "Tottenham Hotspur FC", "Tottenham Hotspur"),
        new FakeTeam(6, "West Bromwich Albion FC", "West Bromwich Albion"),
        new FakeTeam(7, "West Ham United FC", "West Ham United"),
        new FakeTeam(8, "FC Internazionale Milano", "Internazionale"),
        new FakeTeam(9, "Hamburger SV", "Hamburger SV"),
        new FakeTeam(10, "Hertha BSC", "Hertha BSC"),
        new FakeTeam(11, "Olympique Lyonnais", "Olympique Lyonnais"),
        new FakeTeam(12, "Olympique de Marseille", "Olympique Marseille"),
        new FakeTeam(13, "Deportivo Alavés", "Deportivo Alavés"),
        new FakeTeam(14, "Real Club Deportivo de La Coruña", "Deportivo La Coruña"),
    });

    // ---------- exact + token-subset ----------

    [Fact]
    public void Exact_short_name_matches()
    {
        var m = BuildIndex().Match("arsenal");
        Assert.NotNull(m);
        Assert.Equal(1, m!.TeamId);
        Assert.Equal("exact_name", m.Method);
    }

    [Theory]
    [InlineData("leicester", 3)]
    [InlineData("newcastle", 4)]
    [InlineData("tottenham", 5)]
    [InlineData("west-bromwich", 6)]
    [InlineData("west-ham", 7)]
    [InlineData("marseille", 12)]
    public void Token_subset_matches_slug_contained_in_longer_name(string slug, int expectedTeamId)
    {
        var m = BuildIndex().Match(slug);
        Assert.NotNull(m);
        Assert.Equal(expectedTeamId, m!.TeamId);
        Assert.Equal("token_subset", m.Method);
    }

    [Fact]
    public void Hyphenated_multiword_slug_matches_by_tokens()
    {
        // "manchester city" tokens are a subset of "Manchester City FC".
        var m = BuildIndex().Match("manchester-city");
        Assert.NotNull(m);
        Assert.Equal(2, m!.TeamId);
    }

    [Fact]
    public void Alaves_matches_on_its_own_distinct_token()
    {
        // "alaves" uniquely identifies Deportivo Alavés.
        // The shared "deportivo" token is irrelevant because "alaves" is not in any other team.
        var m = BuildIndex().Match("alaves");
        Assert.NotNull(m);
        Assert.Equal(13, m!.TeamId);
        Assert.Equal("token_subset", m.Method);
    }

    // ---------- ambiguity must be rejected, then aliased ----------

    [Fact]
    public void Ambiguous_shared_token_resolves_via_alias_not_token_subset()
    {
        // "deportivo" is a token of both Alavés and La Coruña. Token-subset must
        // reject it as ambiguous; the alias pins it to La Coruña.
        var m = BuildIndex().Match("deportivo");
        Assert.NotNull(m);
        Assert.Equal(14, m!.TeamId);
        Assert.Equal("alias", m.Method);
    }

    // ---------- alias table (genuine name differences) ----------

    [Theory]
    [InlineData("inter-milan", 8)]    // English vs Italian
    [InlineData("hamburg", 9)]        // prefix, not equal token ("hamburger")
    [InlineData("hertha-berlin", 10)] // "berlin" absent from "Hertha BSC"
    [InlineData("lyon", 11)]          // "lyon" vs "lyonnais"
    public void Aliased_slugs_match_their_wyscout_name(string slug, int expectedTeamId)
    {
        var m = BuildIndex().Match(slug);
        Assert.NotNull(m);
        Assert.Equal(expectedTeamId, m!.TeamId);
        Assert.Equal("alias", m.Method);
    }

    // ---------- precision guards ----------

    [Fact]
    public void Short_noise_tokens_do_not_drive_a_match()
    {
        // "fc" alone is below the min token length, so it has no significant
        // tokens and must not match any team.
        Assert.Null(BuildIndex().Match("fc"));
    }

    [Fact]
    public void Unrelated_slug_returns_null()
    {
        Assert.Null(BuildIndex().Match("spal"));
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
        Assert.True(closest!.Value.Ratio < 0.80);
    }
}
