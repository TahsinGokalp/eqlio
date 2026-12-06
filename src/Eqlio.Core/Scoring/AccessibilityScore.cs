namespace Eqlio.Core.Scoring;

/// <summary>
/// The accessibility score of a scan: 0 to 100, from the severity of each issue and the share of checked pages it
/// affects. It reflects the automated checks only and is not a statement of conformance. See
/// <c>docs/score.md</c>, which describes this formula; change both together and raise <see cref="Version"/>.
/// </summary>
public static class AccessibilityScore
{
    /// <summary>The formula's version. Raise it whenever the formula or its weights change.</summary>
    public const int Version = 2;

    /// <summary>How much a load of issues lowers the score: a load of this size halves it.</summary>
    public const double HalfScoreLoad = 6;

    /// <summary>The weight of an issue of this severity that affects every checked page.</summary>
    public static double Weight(string? impact) => Severities.Parse(impact) switch
    {
        Severity.Critical => 10,
        Severity.Serious => 6,
        Severity.Moderate => 3,
        _ => 1,
    };

    /// <summary>
    /// The score of <paramref name="checkedPages"/> pages with the given issues, or <c>null</c> when no page was
    /// checked. Each issue adds its weight times the share of checked pages it affects to the load; the score is
    /// <c>100 × K / (K + load)</c>, rounded down, so it is 100 only without issues.
    /// </summary>
    public static int? Compute(int checkedPages, IEnumerable<ScoredIssue> issues)
    {
        if (checkedPages <= 0)
        {
            return null;
        }

        var load = Load(checkedPages, issues);
        return (int)Math.Floor(100 * HalfScoreLoad / (HalfScoreLoad + load));
    }

    /// <summary>The sum of each issue's weight times the share of checked pages it affects.</summary>
    public static double Load(int checkedPages, IEnumerable<ScoredIssue> issues)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(checkedPages);

        // Sorted so that the sum, and so the score, never depends on the order the issues come in.
        return issues
            .Where(issue => issue.AffectedPages > 0)
            .Select(issue => Weight(issue.Impact) * Math.Min(issue.AffectedPages, checkedPages) / checkedPages)
            .Order()
            .Sum();
    }
}

/// <summary>One issue as the score sees it: its most severe impact and the checked pages it was found on.</summary>
public readonly record struct ScoredIssue(string? Impact, int AffectedPages);

/// <summary>The severities the rule engine reports, most severe first.</summary>
public enum Severity
{
    Critical,
    Serious,
    Moderate,
    Minor,
}

public static class Severities
{
    /// <summary>The severity of an impact name; an unknown or missing one counts as minor.</summary>
    public static Severity Parse(string? impact) => impact?.ToLowerInvariant() switch
    {
        "critical" => Severity.Critical,
        "serious" => Severity.Serious,
        "moderate" => Severity.Moderate,
        _ => Severity.Minor,
    };
}
