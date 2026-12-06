using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Scoring;

/// <summary>Reads what the accessibility score of scans is computed from (see <see cref="AccessibilityScore"/>).</summary>
public static class ScoreQuery
{
    /// <summary>
    /// The score and the issue counts by severity of each given scan. Only failures of rules that check a WCAG
    /// success criterion count, on pages the scan checked, and only issues that are open or fixed: results the
    /// engine could not decide on (unless a person called them a problem), best practices, ignored issues and false
    /// positives are left out. Issues of rules that check only level AAA criteria are counted apart
    /// (<see cref="ScanScore.AaaIssues"/>) and do not change the score.
    /// </summary>
    public static async Task<Dictionary<Guid, ScanScore>> ForScansAsync(
        EqlioDbContext db, IReadOnlyCollection<Guid> scanIds, CancellationToken cancellationToken)
    {
        if (scanIds.Count == 0)
        {
            return [];
        }

        var checkedPages = await db.ScanPages
            .AsNoTracking()
            .Where(page => scanIds.Contains(page.ScanId) && page.Status == ScanPageStatus.Completed)
            .GroupBy(page => page.ScanId)
            .Select(group => new { ScanId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.ScanId, row => row.Count, cancellationToken);

        var issues = await db.ScanIssues
            .AsNoTracking()
            .Where(o => scanIds.Contains(o.ScanId) && o.Kind == ScanIssueKind.Violation && o.PageId != null)
            .Where(o => db.ScanPages.Any(page => page.Id == o.PageId && page.Status == ScanPageStatus.Completed))
            .Where(o => o.EngineRule != null ? !o.EngineRule.BestPractice : !o.Tags.Contains("best-practice"))
            .Where(o => o.Issue == null || o.Issue.Status == IssueStatus.Open || o.Issue.Status == IssueStatus.Fixed)
            // Findings stored before issues were grouped count as an issue each.
            .GroupBy(o => new
            {
                o.ScanId,
                Key = o.IssueId ?? -o.Id,
                AaaOnly = o.EngineRule != null
                    ? !o.EngineRule.Criteria.Any(c => LowerLevelCriteria.Contains(c)) && o.EngineRule.Criteria.Any(c => AaaCriteria.Contains(c))
                    : !o.Tags.Any(t => LowerLevelTags.Contains(t)) && o.Tags.Any(t => AaaTags.Contains(t)),
            })
            .Select(group => new
            {
                group.Key.ScanId,
                group.Key.AaaOnly,
                Rank = group.Min(o => o.Impact == "critical" ? 0 : o.Impact == "serious" ? 1 : o.Impact == "moderate" ? 2 : 3),
                Pages = group.Select(o => o.PageId).Distinct().Count(),
            })
            .ToListAsync(cancellationToken);

        // Scans whose results were removed keep the score they had then.
        var archived = await db.Scans
            .AsNoTracking()
            .Where(scan => scanIds.Contains(scan.Id) && scan.PrunedAt != null && scan.Archive != null)
            .Select(scan => new { scan.Id, scan.Archive })
            .ToDictionaryAsync(row => row.Id, row => row.Archive!.Score, cancellationToken);

        var byScan = issues.Where(issue => !issue.AaaOnly)
            .ToLookup(issue => issue.ScanId, issue => new ScoredIssue(((Severity)issue.Rank).ToString().ToLowerInvariant(), issue.Pages));
        var aaa = issues.Where(issue => issue.AaaOnly).CountBy(issue => issue.ScanId).ToDictionary();
        return scanIds.Distinct().ToDictionary(
            id => id,
            id => archived.TryGetValue(id, out var score)
                ? score
                : ScanScore.From(checkedPages.GetValueOrDefault(id), [.. byScan[id]]) with { AaaIssues = aaa.GetValueOrDefault(id) });
    }

    // The success criteria of level A and AA, and of level AAA, as stored on rules (1.4.3) and as tags (wcag143).
    private static readonly string[] LowerLevelCriteria =
        [.. WcagCatalog.All.Where(c => c.Level != "AAA").Select(c => c.Number)];

    private static readonly string[] AaaCriteria = [.. WcagCatalog.All.Where(c => c.Level == "AAA").Select(c => c.Number)];

    private static readonly string[] LowerLevelTags = [.. WcagCatalog.All.Where(c => c.Level != "AAA").Select(c => c.Tag)];

    private static readonly string[] AaaTags = [.. WcagCatalog.All.Where(c => c.Level == "AAA").Select(c => c.Tag)];

    /// <summary>Whether a rule checks level AAA criteria only, so that its issues do not count in the score.</summary>
    public static bool IsAaaOnly(IReadOnlyCollection<string> criteria) =>
        criteria.Count > 0 && criteria.All(number => WcagCatalog.Find(number)?.Level == "AAA");

    /// <summary>
    /// The scans of a project a project score can come from: finished scans of pages (not of a journey) that checked
    /// at least one page, including scans whose results were removed and that keep their score.
    /// </summary>
    public static System.Linq.Expressions.Expression<Func<Scan, bool>> Scored(Guid projectId) =>
        scan => scan.ProjectId == projectId && scan.Mode != ScanMode.Flow &&
                (scan.Status == ScanStatus.Completed || scan.Status == ScanStatus.Cancelled || scan.Status == ScanStatus.Interrupted) &&
                (scan.PrunedAt == null
                    ? scan.Pages.Any(page => page.Status == ScanPageStatus.Completed)
                    : scan.ArchivedCheckedPages > 0);

    /// <summary>
    /// The score of a project: that of its latest finished scan that checked at least one page. A journey's scan checks
    /// only its own page states, so it does not count.
    /// </summary>
    public static async Task<ProjectScore?> ForProjectAsync(EqlioDbContext db, Guid projectId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Where(Scored(projectId))
            .OrderByDescending(scan => scan.CreatedAt)
            .Select(scan => new { scan.Id, scan.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return null;
        }

        return ProjectScore.From(scan.Id, scan.CreatedAt, (await ForScansAsync(db, [scan.Id], cancellationToken))[scan.Id]);
    }
}

/// <param name="Value">0 to 100; empty while no page has been checked.</param>
/// <param name="Version">The version of the formula (see <c>docs/score.md</c>); scores of different versions do not compare.</param>
/// <param name="Issues">The issues the score counts, by their most severe impact.</param>
/// <param name="AaaIssues">
/// Failures of rules that check only level AAA criteria, counted the same way but apart: they do not change the score.
/// </param>
public record ScanScore(int? Value, int Version, SeverityCounts Issues, int AaaIssues = 0)
{
    public static ScanScore From(int checkedPages, IReadOnlyList<ScoredIssue> issues) =>
        new(AccessibilityScore.Compute(checkedPages, issues), AccessibilityScore.Version, SeverityCounts.Of(issues));
}

/// <param name="ScanId">The scan the score is taken from.</param>
/// <param name="ScannedAt">When that scan was started.</param>
public record ProjectScore(Guid ScanId, DateTimeOffset ScannedAt, int? Value, int Version, SeverityCounts Issues, int AaaIssues = 0)
{
    public static ProjectScore From(Guid scanId, DateTimeOffset scannedAt, ScanScore score) =>
        new(scanId, scannedAt, score.Value, score.Version, score.Issues, score.AaaIssues);
}

public record SeverityCounts(int Critical, int Serious, int Moderate, int Minor)
{
    public static SeverityCounts Of(IEnumerable<ScoredIssue> issues)
    {
        var bySeverity = issues.CountBy(issue => Severities.Parse(issue.Impact)).ToDictionary();
        return new(
            bySeverity.GetValueOrDefault(Severity.Critical),
            bySeverity.GetValueOrDefault(Severity.Serious),
            bySeverity.GetValueOrDefault(Severity.Moderate),
            bySeverity.GetValueOrDefault(Severity.Minor));
    }
}
