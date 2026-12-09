namespace DataProcessor.Processing.Matching;

/// <summary>
/// Minimal view of a dwh player needed to match an TM player against the 
/// Wyscout-sourced dim_player set.
/// DimPlayer satisfies this directly, and tests can supply a lightweight fake
/// </summary>
public interface IPlayerMatchCandidate
{
    int PlayerId { get; }
    string FullName { get; }
    string? ShortName { get; }
    DateOnly? DateOfBirth { get; }
}

/// <summary>
/// Outcome of a successful match:
/// - playerId: the dim_player id of the matched player
/// - method: which tier of matching rules produced the match
/// - confidence: a [0,1] score of how confident the match is (1.0 = exact)
/// </summary>
public sealed record PlayerMatch(int PlayerId, string Method, double Confidence);

/// <summary>
/// Resolves a Transfermarkt player (name + date of birth) to a dwh player id
/// by name and date-of-birth similarity against the Wyscout-sourced dim_player set
/// </summary>
public sealed class WyscoutPlayerMatcher
{
    // Minimum fuzzy string similarity needed when the date of births already match
    private const double DobFuzzyThreshold = 0.65;

    // Tokens shorter than this are dropped as noise
    private const int MinTokenLength = 3;

    // A single shared token this long is strong enough to match on its own
    private const int LongTokenLength = 6;

    private sealed record IndexedPlayer(
        int PlayerId,
        string FullNorm,
        string ShortNorm,
        HashSet<string> Tokens,
        DateOnly? Dob);

    private readonly List<IndexedPlayer> _all = new();
    private readonly Dictionary<string, int> _exactNames = new();          // normalized name -> playerId
    private readonly Dictionary<DateOnly, List<IndexedPlayer>> _byDob = new();

    /// <summary>
    /// Builds the lookup index once from the dwh player set
    /// </summary>
    public WyscoutPlayerMatcher(IEnumerable<IPlayerMatchCandidate> candidates)
    {
        foreach (var c in candidates)
        {
            var fullNorm = PlayerMatchText.Normalize(c.FullName);
            var shortNorm = PlayerMatchText.Normalize(c.ShortName);
            var tokens = PlayerMatchText.Tokenize($"{fullNorm} {shortNorm}", MinTokenLength);

            var indexed = new IndexedPlayer(c.PlayerId, fullNorm, shortNorm, tokens, c.DateOfBirth);
            _all.Add(indexed);

            if (fullNorm.Length > 0)
                _exactNames.TryAdd(fullNorm, c.PlayerId);
            if (shortNorm.Length > 0)
                _exactNames.TryAdd(shortNorm, c.PlayerId);

            if (c.DateOfBirth is { } dob)
            {
                if (!_byDob.TryGetValue(dob, out var list))
                    _byDob[dob] = list = new List<IndexedPlayer>();
                list.Add(indexed);
            }
        }
    }

    /// <summary>
    /// Attempts to resolve a Transfermarkt player to a dwh player id
    /// Returns null if no tier is confident enough
    /// </summary>
    public PlayerMatch? Match(string? tmName, DateOnly? tmDob)
    {
        var name = PlayerMatchText.Normalize(tmName);
        if (name.Length == 0)
            return null;

        // Tier 1: exact normalized name
        if (_exactNames.TryGetValue(name, out var exactId))
            return new PlayerMatch(exactId, "exact_name", 1.0);

        var tmTokens = PlayerMatchText.Tokenize(name, MinTokenLength);
        if (tmTokens.Count == 0)
            return null;

        var tmCollapsed = name.Replace(" ", "");

        // Tier 2: date of birth agrees (including a day/month-transposed variant),
        // then confirm with a shared token, a collapsed-name containment, or fuzz.
        foreach (var dobVariant in PlayerMatchText.DobVariants(tmDob))
        {
            if (!_byDob.TryGetValue(dobVariant, out var sameDob))
                continue;

            foreach (var cand in sameDob)
            {
                if (tmTokens.Overlaps(cand.Tokens))
                    return new PlayerMatch(cand.PlayerId, "dob_and_token", 0.95);

                var candCollapsed = cand.FullNorm.Replace(" ", "");
                if (tmCollapsed.Length > 0 &&
                    (candCollapsed.Contains(tmCollapsed) || tmCollapsed.Contains(candCollapsed)))
                    return new PlayerMatch(cand.PlayerId, "dob_collapsed_name", 0.90);

                foreach (var candName in new[] { cand.FullNorm, cand.ShortNorm })
                {
                    if (candName.Length == 0)
                        continue;
                    var ratio = PlayerMatchText.Similarity(name, candName);
                    if (ratio >= DobFuzzyThreshold)
                        return new PlayerMatch(cand.PlayerId, "dob_fuzzy", Math.Round(ratio, 2));
                }
            }
        }

        // Tier 3: no reliable date of birth agreement; fall back to token overlap.
        // Two shared significant tokens, or one long shared token with a subset
        // relationship, are treated as a match (lower confidence).
        foreach (var cand in _all)
        {
            var shared = new HashSet<string>(tmTokens);
            shared.IntersectWith(cand.Tokens);

            if (shared.Count >= 2)
                return new PlayerMatch(cand.PlayerId, "multi_token_overlap", 0.80);

            if (shared.Count == 1 && shared.Any(t => t.Length >= LongTokenLength) &&
                (tmTokens.IsSubsetOf(cand.Tokens) || cand.Tokens.IsSubsetOf(tmTokens)))
                return new PlayerMatch(cand.PlayerId, "long_token_subset", 0.75);
        }

        return null;
    }
}