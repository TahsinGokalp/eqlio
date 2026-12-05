using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Retention;

/// <summary>
/// Removes scan data: the results of scans past a retention rule, a scan someone deletes, or every scan of a project
/// (see <c>docs/retention.md</c>). Issues, their status history and comments are never removed here.
/// </summary>
public static class DataCleanup
{
    /// <summary>
    /// Scans an audit's sample was drawn from. Their results are evidence of the audit, so a retention rule leaves them
    /// alone, whatever state the audit is in.
    /// </summary>
    public static IQueryable<Guid> AuditScans(EqlioDbContext db) =>
        db.Audits.Where(audit => audit.SampleScanId != null).Select(audit => audit.SampleScanId!.Value);

    /// <summary>Scans the sample of a completed or locked audit was drawn from; nobody can delete them.</summary>
    public static IQueryable<Guid> LockedAuditScans(EqlioDbContext db) =>
        db.Audits
            .Where(audit => audit.SampleScanId != null && (audit.Status == AuditStatus.Completed || audit.LockedAt != null))
            .Select(audit => audit.SampleScanId!.Value);

    /// <summary>
    /// The finished scans of a project whose results a retention rule removes now: those past the latest
    /// <see cref="RetentionSettings.KeepScans"/> finished scans, or started more than
    /// <see cref="RetentionSettings.KeepDays"/> days ago. Never removed: scans still waiting or running, scans of an
    /// audit's sample, and the latest completed scan of the project and of each of its journeys, which the next scan
    /// is compared with.
    /// </summary>
    public static async Task<IReadOnlyList<Guid>> ExpiredScansAsync(
        EqlioDbContext db, Guid projectId, RetentionSettings rule, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (rule.Unlimited)
        {
            return [];
        }

        var scans = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.ProjectId == projectId &&
                           scan.Status != ScanStatus.Pending && scan.Status != ScanStatus.Running)
            .Select(scan => new { scan.Id, scan.CreatedAt, scan.Status, scan.Mode, scan.FlowId, scan.PrunedAt })
            .ToListAsync(cancellationToken);
        var protectedScans = (await AuditScans(db).ToListAsync(cancellationToken)).ToHashSet();

        // The scan a new scan would be compared with (see ScanComparison.PreviousAsync).
        foreach (var latest in scans
                     .Where(scan => scan.Status == ScanStatus.Completed)
                     .GroupBy(scan => (Flow: scan.Mode == ScanMode.Flow, scan.FlowId))
                     .Select(group => group.MaxBy(scan => scan.CreatedAt)!))
        {
            protectedScans.Add(latest.Id);
        }

        var ordered = scans.OrderByDescending(scan => scan.CreatedAt).ThenByDescending(scan => scan.Id).ToList();
        var cutoff = rule.KeepDays is { } days ? now.AddDays(-days) : (DateTimeOffset?)null;
        return [.. ordered
            .Where((scan, index) => (rule.KeepScans is { } keep && index >= keep) || (cutoff is { } before && scan.CreatedAt < before))
            .Where(scan => scan.PrunedAt is null && !protectedScans.Contains(scan.Id))
            .OrderBy(scan => scan.CreatedAt)
            .Select(scan => scan.Id)];
    }

    /// <summary>
    /// Removes the results of a finished scan and keeps the scan with its counts and score (<see cref="Scan.Archive"/>).
    /// Its pages, findings, keyboard walks, page contents, reports and every file are removed, except the findings that
    /// are the latest occurrence of an issue and their pages, so the issue keeps its rule, elements and pages; their
    /// screenshots are removed too. Does nothing for a scan that is not finished or already pruned.
    /// </summary>
    public static async Task<CleanupCounts> PruneAsync(
        EqlioDbContext db, EvidenceStore evidence, Guid scanId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.FirstOrDefaultAsync(scan => scan.Id == scanId && scan.PrunedAt == null, cancellationToken);
        if (scan is null || !scan.IsFinished)
        {
            return CleanupCounts.None;
        }

        var pages = db.ScanPages.Where(page => page.ScanId == scanId);
        var findings = db.ScanIssues.Where(o => o.ScanId == scanId);
        var archive = new ScanArchive(
            await pages.CountAsync(page => page.Reason != ScanPageReason.Robots, cancellationToken),
            await pages.CountAsync(page => page.Reason != ScanPageReason.Robots &&
                                           page.Status != ScanPageStatus.Queued && page.Status != ScanPageStatus.Running, cancellationToken),
            await findings.CountAsync(o => o.Kind == ScanIssueKind.Violation, cancellationToken),
            await findings.CountAsync(o => o.Kind == ScanIssueKind.NeedsReview, cancellationToken),
            (await ScoreQuery.ForScansAsync(db, [scanId], cancellationToken))[scanId]);
        var checkedPages = await pages.CountAsync(page => page.Status == ScanPageStatus.Completed, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var reports = await db.ScanReports.Where(report => report.ScanId == scanId).ExecuteDeleteAsync(cancellationToken);

        // The latest occurrence of an issue stays, so the issue can still be listed and opened.
        var removedFindings = await findings
            .Where(o => o.IssueId == null || o.Issue!.LastScanId != scanId)
            .ExecuteDeleteAsync(cancellationToken);
        var removedPages = await pages
            .Where(page => !db.ScanIssues.Any(o => o.PageId == page.Id))
            .ExecuteDeleteAsync(cancellationToken);
        await db.ScanPageInventories.Where(i => pages.Any(page => page.Id == i.PageId)).ExecuteDeleteAsync(cancellationToken);
        await db.ScanPageKeyboards.Where(k => pages.Any(page => page.Id == k.PageId)).ExecuteDeleteAsync(cancellationToken);
        await pages.ExecuteUpdateAsync(set => set.SetProperty(page => page.ScreenshotPath, (string?)null), cancellationToken);
        await findings.ExecuteUpdateAsync(set => set
            .SetProperty(o => o.ScreenshotPath, (string?)null)
            .SetProperty(o => o.BeforeScreenshotPath, (string?)null), cancellationToken);

        scan.PrunedAt = now;
        scan.Archive = archive;
        scan.ArchivedCheckedPages = checkedPages;
        scan.FlowSteps = scan.FlowSteps?.Select(step => step with { ScreenshotPath = null }).ToList();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.ChangeTracker.Clear();

        var files = evidence.ScanUsage(scanId);
        evidence.DeleteScan(scanId);
        return new CleanupCounts(1, removedPages, removedFindings, reports, files.Files, files.Bytes);
    }

    /// <summary>
    /// Deletes a scan with its pages, findings, reports and files. Issues last found by it then point at the latest
    /// remaining scan that found them. Returns null when there is no such scan.
    /// </summary>
    public static async Task<CleanupCounts?> DeleteScanAsync(
        EqlioDbContext db, EvidenceStore evidence, Guid scanId, CancellationToken cancellationToken)
    {
        var projectId = await db.Scans.Where(scan => scan.Id == scanId).Select(scan => (Guid?)scan.ProjectId).FirstOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return null;
        }

        var pages = await db.ScanPages.CountAsync(page => page.ScanId == scanId, cancellationToken);
        var findings = await db.ScanIssues.CountAsync(o => o.ScanId == scanId, cancellationToken);
        var reports = await db.ScanReports.CountAsync(report => report.ScanId == scanId, cancellationToken);
        if (await db.Scans.Where(scan => scan.Id == scanId).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return null;
        }

        await RepointIssuesAsync(db, projectId.Value, cancellationToken);
        var files = evidence.ScanUsage(scanId);
        evidence.DeleteScan(scanId);
        return new CleanupCounts(1, pages, findings, reports, files.Files, files.Bytes);
    }

    /// <summary>
    /// Deletes every finished scan of a project with its results, except scans of a completed or locked audit's sample.
    /// Scans still waiting or running are left to finish.
    /// </summary>
    public static async Task<CleanupCounts> DeleteProjectScansAsync(
        EqlioDbContext db, EvidenceStore evidence, Guid projectId, CancellationToken cancellationToken)
    {
        var locked = LockedAuditScans(db);
        var ids = await db.Scans
            .Where(scan => scan.ProjectId == projectId && scan.Status != ScanStatus.Pending && scan.Status != ScanStatus.Running &&
                           !locked.Contains(scan.Id))
            .Select(scan => scan.Id)
            .ToListAsync(cancellationToken);
        if (ids.Count == 0)
        {
            return CleanupCounts.None;
        }

        var pages = await db.ScanPages.CountAsync(page => ids.Contains(page.ScanId), cancellationToken);
        var findings = await db.ScanIssues.CountAsync(o => ids.Contains(o.ScanId), cancellationToken);
        var reports = await db.ScanReports.CountAsync(report => ids.Contains(report.ScanId), cancellationToken);
        var deleted = await db.Scans.Where(scan => ids.Contains(scan.Id)).ExecuteDeleteAsync(cancellationToken);
        await RepointIssuesAsync(db, projectId, cancellationToken);

        var files = FileUsage.None;
        foreach (var id in ids)
        {
            files += evidence.ScanUsage(id);
            evidence.DeleteScan(id);
        }

        return new CleanupCounts(deleted, pages, findings, reports, files.Files, files.Bytes);
    }

    /// <summary>
    /// Applies the retention rules: each project's own rule, or the installation's. Writes a
    /// <see cref="CleanupRecord"/> for each project something was removed from.
    /// </summary>
    public static async Task<CleanupCounts> ApplyRetentionAsync(
        EqlioDbContext db, EvidenceStore evidence, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var defaults = (await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken))?.Retention ?? new RetentionSettings();
        var projects = await db.Projects.AsNoTracking().OrderBy(project => project.CreatedAt).ToListAsync(cancellationToken);

        var total = CleanupCounts.None;
        foreach (var project in projects)
        {
            var rule = project.Retention ?? defaults;
            var expired = await ExpiredScansAsync(db, project.Id, rule, now, cancellationToken);
            if (expired.Count == 0)
            {
                continue;
            }

            var counts = CleanupCounts.None;
            foreach (var scanId in expired)
            {
                cancellationToken.ThrowIfCancellationRequested();
                counts = counts.Plus(await PruneAsync(db, evidence, scanId, now, cancellationToken));
            }

            if (counts.Scans > 0)
            {
                await RecordAsync(db, CleanupKind.Retention, project.Id, null, now, counts, cancellationToken);
                total = total.Plus(counts);
            }
        }

        return total;
    }

    /// <summary>Records how much was removed.</summary>
    public static async Task RecordAsync(
        EqlioDbContext db, CleanupKind kind, Guid? projectId, Guid? userId, DateTimeOffset at, CleanupCounts counts, CancellationToken cancellationToken)
    {
        var record = new CleanupRecord { Kind = kind, ProjectId = projectId, UserId = userId, At = at };
        record.Add(counts);
        db.CleanupRecords.Add(record);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Issues whose latest scan was deleted point at the latest remaining scan that found them.</summary>
    private static Task<int> RepointIssuesAsync(EqlioDbContext db, Guid projectId, CancellationToken cancellationToken) =>
        db.Issues
            .Where(issue => issue.ProjectId == projectId && issue.LastScanId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(issue => issue.LastScanId, issue => db.ScanIssues
                .Where(o => o.IssueId == issue.Id)
                .Join(db.Scans, o => o.ScanId, scan => scan.Id, (o, scan) => scan)
                .OrderByDescending(scan => scan.CreatedAt)
                .Select(scan => (Guid?)scan.Id)
                .FirstOrDefault()), cancellationToken);
}
