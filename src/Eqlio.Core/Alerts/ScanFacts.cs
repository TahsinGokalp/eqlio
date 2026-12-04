using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Alerts;

/// <summary>An issue that a scan found new, found again after it was fixed, or no longer found.</summary>
/// <param name="Impact">The most severe impact of its occurrences in the scan that found it.</param>
/// <param name="Help">The rule's short English name, as the engine gave it.</param>
/// <param name="Pages">The pages it was on in that scan.</param>
public sealed record AlertIssue(long Id, string RuleId, string Impact, string Help, ScanChangeKind Change, int Pages);

/// <summary>What alerts and webhook events say about a finished scan.</summary>
/// <param name="NewIssues">New and reopened issues, most severe first; empty unless the scan completed.</param>
/// <param name="FixedIssues">Issues the scan no longer found; empty unless the scan completed.</param>
public sealed record ScanFacts(
    Scan Scan,
    Project Project,
    int CheckedPages,
    ScanScore? Score,
    Guid? ComparedScanId,
    ScanScore? PreviousScore,
    IReadOnlyList<AlertIssue> NewIssues,
    IReadOnlyList<AlertIssue> FixedIssues)
{
    public bool Failed => Scan.Status is ScanStatus.Failed or ScanStatus.Interrupted;

    public bool Completed => Scan.Status == ScanStatus.Completed;

    /// <summary>How many points the score fell by against the compared scan; null when the two cannot be compared.</summary>
    public int? ScoreDrop =>
        Score is { Value: { } now } && PreviousScore is { Value: { } before } && Score.Version == PreviousScore.Version
            ? before - now
            : null;

    /// <summary>
    /// Reads the facts of a finished scan. Issues are those the score counts (see <see cref="ScoreQuery"/>): failures of
    /// WCAG rules, not best practices, on checked pages; new ones only while open, fixed ones only while fixed.
    /// </summary>
    public static async Task<ScanFacts?> LoadAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.AsNoTracking().Include(s => s.Project).FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken);
        if (scan?.Project is null)
        {
            return null;
        }

        var checkedPages = await db.ScanPages.CountAsync(
            page => page.ScanId == scanId && page.Status == ScanPageStatus.Completed, cancellationToken);
        if (scan.Status != ScanStatus.Completed)
        {
            return new ScanFacts(scan, scan.Project, checkedPages, null, null, null, [], []);
        }

        var compared = scan.ComparedScanId;
        var scores = await ScoreQuery.ForScansAsync(db, compared is { } c ? [scanId, c] : [scanId], cancellationToken);
        var changes = await db.ScanChanges
            .AsNoTracking()
            .Where(change => change.ScanId == scanId && change.Kind != ScanChangeKind.Recurring)
            .Select(change => new { change.IssueId, change.Kind })
            .ToListAsync(cancellationToken);

        var found = changes.Where(c => c.Kind is ScanChangeKind.New or ScanChangeKind.Reopened).ToDictionary(c => c.IssueId, c => c.Kind);
        var gone = changes.Where(c => c.Kind == ScanChangeKind.Fixed).ToDictionary(c => c.IssueId, c => c.Kind);
        var newIssues = await IssuesAsync(db, scanId, found, IssueStatus.Open, cancellationToken);
        var fixedIssues = compared is { } earlier
            ? await IssuesAsync(db, earlier, gone, IssueStatus.Fixed, cancellationToken)
            : [];

        return new ScanFacts(
            scan,
            scan.Project,
            checkedPages,
            scores[scanId],
            compared,
            compared is { } previous ? scores[previous] : null,
            newIssues,
            fixedIssues);
    }

    private static async Task<IReadOnlyList<AlertIssue>> IssuesAsync(
        EqlioDbContext db, Guid scanId, Dictionary<long, ScanChangeKind> changes, IssueStatus status, CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
        {
            return [];
        }

        var ids = changes.Keys.ToList();
        var rows = await db.ScanIssues
            .AsNoTracking()
            .Where(o => o.ScanId == scanId && o.IssueId != null && ids.Contains(o.IssueId.Value))
            .Where(o => o.Kind == ScanIssueKind.Violation && o.PageId != null)
            .Where(o => db.ScanPages.Any(page => page.Id == o.PageId && page.Status == ScanPageStatus.Completed))
            .Where(o => o.EngineRule != null ? !o.EngineRule.BestPractice : !o.Tags.Contains("best-practice"))
            .Where(o => o.Issue!.Status == status)
            .GroupBy(o => o.IssueId!.Value)
            .Select(group => new
            {
                IssueId = group.Key,
                Rank = group.Min(o => o.Impact == "critical" ? 0 : o.Impact == "serious" ? 1 : o.Impact == "moderate" ? 2 : 3),
                Pages = group.Select(o => o.PageId).Distinct().Count(),
                RuleId = group.Max(o => o.RuleId)!,
                Help = group.Max(o => o.Help)!,
            })
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(row => row.Rank)
            .ThenByDescending(row => row.Pages)
            .ThenBy(row => row.RuleId, StringComparer.Ordinal)
            .ThenBy(row => row.IssueId)
            .Select(row => new AlertIssue(row.IssueId, row.RuleId, ((Severity)row.Rank).ToString().ToLowerInvariant(), row.Help, changes[row.IssueId], row.Pages))
            .ToList();
    }
}
