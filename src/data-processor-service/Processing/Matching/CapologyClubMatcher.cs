namespace DataProcessor.Processing.Matching;

/// <summary>
/// Minimal view of a dwh team needed to match a Capology club slug against the
/// Wyscout-sourced dim_team set. 
/// DimTeam satisfies this directly, and test can supply a lightweight fake
/// </summary>
public interface IClubMatchCandidate
{
    int TeamId { get; }
    string OfficialName { get; }
    string? ShortName { get; }
}

/// <summary>
/// Outcome of a club match: 
/// - teamId: the dim_team id of the matched team
/// - method: which tier of matching rules produced the match
/// - confidence: a [0,1] score of how confident the match is (1.0 = exact)
/// </summary>
public sealed record ClubMatch(int TeamId, string Method, double Confidence);

/// <summary>
/// Resolves a Capology club slug (e.g. "manchester-city", "psg", "spal") to a
/// dwh team id by name similarity against the Wyscout-sourced dim_team set.
/// Matching tiers:
/// - alias: explicit slug -> exact Wyscout name, for exceptions (e.g. "lyon" -> "Olympique Lyonnais")
/// - exact_name: normalized slug equals a team's official or short name.
/// - token_subset: the significant slug tokens are present in exactly one team's name tokens
/// / fuzzy: last-resort string similarity above a strict threshold.
///
/// Slugs that clear no tier are reported by the caller so an alias can be added.
/// </summary>

public sealed class CapologyClubMatcher
{
    // Minimum fuzzy string similarity needed for a match to be accepted
    private const double FuzzyThreshold = 0.80;
    // Tokens shorter than this are dropped as noise (FC, AC, SV, de, ...).
    private const int MinTokenLength = 3;

    /// <summary>
    /// Normalized Capology slug -> exact Wyscout official name
    /// Populate from the misses the strict matcher reports.
    /// </summary>
    private static readonly Dictionary<string, string> SlugAliases = new()
    {
        ["inter milan"]   = "FC Internazionale Milano",
        ["hamburg"]       = "Hamburger SV",
        ["hertha berlin"] = "Hertha BSC",
        ["lyon"]          = "Olympique Lyonnais",
        ["deportivo"]     = "Real Club Deportivo de La Coruña",
    };

    private sealed record IndexedTeam(int TeamId, string OfficialNorm, string ShortNorm);

    private readonly List<IndexedTeam> _teams = new();
    private readonly Dictionary<string, int> _exactNames = new();   // normalized name -> teamId

    /// <summary>
    /// Builds the lookup index once from the dwh team set
    /// </summary>
    public CapologyClubMatcher(IEnumerable<IClubMatchCandidate> candidates)
    {
        foreach (var c in candidates)
        {
            var officialNorm = PlayerMatchText.Normalize(c.OfficialName);
            var shortNorm = PlayerMatchText.Normalize(c.ShortName);

            // Collect the significant tokens of both names for the token-subset tier
            var tokens = PlayerMatchText.Tokenize($"{officialNorm} {shortNorm}", MinTokenLength);

            var indexed = new IndexedTeam(c.TeamId, officialNorm, shortNorm);
            _teams.Add(indexed);

            if (officialNorm.Length > 0)
                _exactNames.TryAdd(officialNorm, c.TeamId);
            if (shortNorm.Length > 0)
                _exactNames.TryAdd(shortNorm, c.TeamId);
        }
    }

    /// <summary>
    /// Find the closest candidate team to a Capology slug. Returns:
    /// - The closest team's id
    /// - The closest team's name
    /// - The similarity ratio of that name to the slug
    /// </summary>
    public (int TeamId, string Name, double Ratio)? ClosestCandidate(string? slug)
    {
        var normalizedSlug = PlayerMatchText.Normalize(slug);
        if (normalizedSlug.Length == 0 || _teams.Count == 0)
            return null;

        int bestTeamId = -1;
        string bestName = string.Empty;
        double bestRatio = 0.0;
        foreach (var team in _teams)
        {
            foreach (var name in new[] { team.OfficialNorm, team.ShortNorm })
            {
                if (name.Length == 0)
                    continue;
                var ratio = PlayerMatchText.Similarity(normalizedSlug, name);
                if (ratio > bestRatio)
                {
                    bestRatio = ratio;
                    bestTeamId = team.TeamId;
                    bestName = name;
                }
            }
        }

        return bestTeamId >= 0 ? (bestTeamId, bestName, Math.Round(bestRatio, 2)) : null;
    }

    /// <summary>
    /// Attempts to resolve a Capology club slug to a dwh team id
    /// Returns null if no tier is confident enough
    /// </summary>
    public ClubMatch? Match(string? slug)
    {
        var normalizedSlug = PlayerMatchText.Normalize(slug);
        if (normalizedSlug.Length == 0)
            return null;

        // Tier 1: explicit alias -> exact Wyscout name
        if (SlugAliases.TryGetValue(normalizedSlug, out var aliasName))
        {
            var aliasNorm = PlayerMatchText.Normalize(aliasName);
            if (_exactNames.TryGetValue(aliasNorm, out var aliasId))
                return new ClubMatch(aliasId, "alias", 1.0);
        }

        // Tier 2: exact normalized name
        if (_exactNames.TryGetValue(normalizedSlug, out var exactId))
            return new ClubMatch(exactId, "exact_name", 1.0);

        // Tier 3: token-subset match
        var slugTokens = PlayerMatchText.Tokenize(normalizedSlug, MinTokenLength);
        if (slugTokens.Count > 0)
        {
            int subsetTeamId = -1;
            int subsetHits = 0;
            foreach (var team in _teams)
            {
                var teamTokens = PlayerMatchText.Tokenize($"{team.OfficialNorm} {team.ShortNorm}", MinTokenLength);
                if (slugTokens.IsSubsetOf(teamTokens))
                {
                    subsetHits++;
                    subsetTeamId = team.TeamId;
                    if (subsetHits > 1)
                        break;
                }
            }
            if (subsetHits == 1)
                return new ClubMatch(subsetTeamId, "token_subset", 0.90);
        }

        // Tier 4: strict fuzzy match against official and short names
        var closest = ClosestCandidate(slug);
        if (closest is { } c && c.Ratio >= FuzzyThreshold)
            return new ClubMatch(c.TeamId, "fuzzy", c.Ratio);

        return null;
    }
}