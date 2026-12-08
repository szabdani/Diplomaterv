using DataProcessor.Processing.Matching;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Tests the Transfermarkt -> Wyscout player matcher
/// The matcher must resolve a TM (name, date-of-birth) to a dwh player id when they are the same person
/// </summary>
public class WyscoutPlayerMatcherTests
{
    private sealed record FakePlayer(
        int PlayerId, string FullName, string? ShortName, DateOnly? DateOfBirth) : IPlayerMatchCandidate;

    /// <summary>
    /// A small, realistic Wyscout-style index with a few tricky names
    /// </summary>
    private static WyscoutPlayerMatcher BuildIndex() => new(new IPlayerMatchCandidate[]
    {
        new FakePlayer(1, "Roman Weidenfeller", "R. Weidenfeller", new DateOnly(1980, 8, 6)),
        new FakePlayer(2, "Ibrahima Konat\\u00e9", "I. Konat\\u00e9", new DateOnly(1999, 5, 25)),
        new FakePlayer(3, "Kolbeinn Sig\\u00fe\\u00f3rsson", "K. Sig\\u00fe\\u00f3rsson", new DateOnly(1990, 3, 14)),
        new FakePlayer(4, "Thiago Alcantara", "Thiago", new DateOnly(1991, 4, 11)),
        new FakePlayer(5, "Thiago Silva", "T. Silva", new DateOnly(1984, 9, 22)),
        new FakePlayer(6, "Alvaro Morata", "Morata", new DateOnly(1992, 10, 23)),
    });

    [Fact]
    public void Exact_name_matches_with_full_confidence()
    {
        var m = BuildIndex().Match("Roman Weidenfeller", new DateOnly(1980, 8, 6));
        Assert.NotNull(m);
        Assert.Equal(1, m!.PlayerId);
        Assert.Equal("exact_name", m.Method);
        Assert.Equal(1.0, m.Confidence);
    }

    [Fact]
    public void Unmatched_tm_player_returns_null()
    {
        var m = BuildIndex().Match("Enzo Loiodice", new DateOnly(2000, 11, 27));
        Assert.Null(m);
    }

    [Fact]
    public void Accented_name_matches_through_escape_and_accent_normalization()
    {
        var m = BuildIndex().Match("Ibrahima Konaté", new DateOnly(1999, 5, 25));
        Assert.NotNull(m);
        Assert.Equal(2, m!.PlayerId);
    }

    [Fact]
    public void Dob_disambiguates_shared_surname()
    {
        var thiagoAlcantara = BuildIndex().Match("Thiago Alcantara", new DateOnly(1991, 4, 11));
        var thiagoSilva = BuildIndex().Match("Thiago Silva", new DateOnly(1984, 9, 22));

        Assert.Equal(4, thiagoAlcantara!.PlayerId);
        Assert.Equal(5, thiagoSilva!.PlayerId);
    }

    [Fact]
    public void Dob_and_token_matches_when_name_differs_slightly_but_dob_agrees()
    {
        var m = BuildIndex().Match("Morata", new DateOnly(1992, 10, 23));
        Assert.NotNull(m);
        Assert.Equal(6, m!.PlayerId);
    }

    [Fact]
    public void Transposed_day_month_dob_still_matches()
    {
        var m = BuildIndex().Match("Roman Weidenfeller", new DateOnly(1980, 6, 8));
        Assert.NotNull(m);
        Assert.Equal(1, m!.PlayerId);
    }

    [Fact]
    public void Wrong_dob_and_no_token_overlap_returns_null()
    {
        var m = BuildIndex().Match("Unknown Person", new DateOnly(1995, 1, 1));
        Assert.Null(m);
    }

    [Theory]
    [InlineData("Ibrahima Konat\\u00e9", "ibrahima konate")]
    [InlineData("Álvaro Morata", "alvaro morata")]
    [InlineData("  O.G.C.  Nice ", "o g c nice")]
    [InlineData(null, "")]
    public void Normalize_decodes_escapes_strips_accents_and_punctuation(string? input, string expected)
    {
        Assert.Equal(expected, PlayerMatchText.Normalize(input));
    }

    [Fact]
    public void Tokenize_drops_short_noise_tokens()
    {
        var tokens = PlayerMatchText.Tokenize("de la cruz jr roberto");
        Assert.Contains("cruz", tokens);
        Assert.Contains("roberto", tokens);
        Assert.DoesNotContain("de", tokens);
        Assert.DoesNotContain("la", tokens);
        Assert.DoesNotContain("jr", tokens);
    }
}