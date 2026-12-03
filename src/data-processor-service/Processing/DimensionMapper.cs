using DataProcessor.Model;
using System.Text.RegularExpressions;

namespace DataProcessor.Processing;

/// <summary>
/// Pure mapping functions from raw Wyscout DTOs to warehouse dimension entities
/// These can be unit-tested in isolation, without any database or I/O
/// </summary>
public static class DimensionMapper
{
    /// <summary>
    /// Wyscout 'type' value for club (domestic) entities
    /// International (national) competitions are dropped
    /// </summary>
    public const string ClubType = "club";

    /// <summary>
    /// Returns true if a competition is in scope for the warehouse (domestic leagues only)
    /// </summary>
    public static bool IsInScope(WyscoutCompetitionDto competition) =>
        string.Equals(competition.Type, ClubType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Returns true if a team is in scope for the warehouse (domestic clubs only)
    /// </summary>
    public static bool IsInScope(WyscoutTeamDto team) =>
        string.Equals(team.Type, ClubType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Matches a literal "\uXXXX" escape sequence (a real backslash, not a control char).
    /// </summary>
    private static readonly Regex LiteralUnicodeEscape = new(@"\\u(?<hex>[0-9A-Fa-f]{4})", RegexOptions.Compiled);

    /// <summary>
    /// The public Wyscout dataset stores accented names with a literal "\uXXXX" escape text
    /// The scraper keeps the format, so this function decodes those escapes back into real Unicode characters
    ///
    /// Returns null/empty inputs unchanged so callers keep control over null vs empty-string semantics
    /// </summary>
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(value))]
    internal static string? DecodeWyscoutEscapes(string? value)
    {
        if (string.IsNullOrEmpty(value) || !value.Contains("\\u"))
            return value;

        return LiteralUnicodeEscape.Replace(
            value,
            m => ((char)Convert.ToInt32(m.Groups["hex"].Value, 16)).ToString());
    }


    /// <summary>
    /// Maps a raw Wyscout competition to a dim_competition entity
    /// </summary>
    public static DimCompetition ToDimCompetition(WyscoutCompetitionDto dto) => new()
    {
        WyCompetitionId = dto.WyId,
        Name = DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        Country = DecodeWyscoutEscapes(dto.Area?.Name) ?? string.Empty,
    };

    /// <summary>
    /// Maps a raw Wyscout team to a dim_team entity
    /// </summary>
    public static DimTeam ToDimTeam(WyscoutTeamDto dto) => new()
    {
        WyTeamId = dto.WyId,
        OfficialName = DecodeWyscoutEscapes(dto.OfficialName) ?? DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        ShortName = DecodeWyscoutEscapes(dto.Name) ?? string.Empty,
        CompetitionId = null, // the ETL resolves this later by looking up the competition from match data
    };
}
