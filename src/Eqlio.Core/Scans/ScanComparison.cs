using Eqlio.Core.Data;
using Eqlio.Core.Rules;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Scans;

/// <summary>
/// Compares two scans of a project: which issues are new, fixed, found again or back. Only what both scans could see
/// is compared: the pages both checked (matched by <see cref="PageAddress.Key"/>), at the screen sizes both checked
/// them in, for the rules both ran. An issue on a page the other scan did not check, or could not load, is in no group,
/// so a page that failed is never taken as fixed.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><b>Recurring</b>: found by both scans.</item>
/// <item><b>Fixed</b>: found by the earlier scan only; the later one ran its rule and checked every page the issue was
/// on, at every screen size it was found at there.</item>
/// <item><b>New</b>: found by the later scan only, on at least one page the earlier one checked at one of the same screen
/// sizes and with the rule run; never found by a scan before the earlier one.</item>
/// <item><b>Reopened</b>: as new, but a scan before the earlier one had found it.</item>
/// </list>
/// The comparison of a completed scan with the completed scan before it is stored with the scan when it finishes
/// (<see cref="StoreAsync"/>); any two scans of a project can be compared on request (<see cref="CompareAsync"/>).
/// </remarks>
public static class ScanComparison
{
    /// <summary>The result of comparing <see cref="EarlierScanId"/> with <see cref="LaterScanId"/>.</summary>
    /// <param name="CommonPageCount">The pages both scans checked.</param>
    /// <param name="Changes">The kind of change of each issue that is in a group.</param>
    public sealed record Result(Guid EarlierScanId, Guid LaterScanId, int CommonPageCount, IReadOnlyDictionary<long, ScanChangeKind> Changes);

    /// <summary>
    /// The latest completed scan of the same project that was created before scan <paramref name="scanId"/>: for a
    /// journey's scan, of the same journey; otherwise a site or page scan.
    /// </summary>
    public static Task<Guid?> PreviousAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken = default) =>
        db.Scans
            .AsNoTracking()
            .Where(scan => scan.Id == scanId)
            .SelectMany(scan => db.Scans.Where(other => other.ProjectId == scan.ProjectId
                && other.Id != scan.Id
                && other.Status == ScanStatus.Completed
                && other.PrunedAt == null
                && other.CreatedAt < scan.CreatedAt
                // A journey is compared with an earlier run of the same journey, other scans with other scans.
                && (other.Mode == ScanMode.Flow) == (scan.Mode == ScanMode.Flow)
                && other.FlowId == scan.FlowId))
            .OrderByDescending(other => other.CreatedAt)
            .Select(other => (Guid?)other.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Compares completed scan <paramref name="scanId"/> with the completed scan before it and stores the result with
    /// the scan, replacing a stored one. Does nothing unless the scan is completed; a scan without one before it is
    /// marked as compared with nothing.
    /// </summary>
    /// <returns>The comparison, or null when there was nothing to compare with.</returns>
    public static async Task<Result?> StoreAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken = default)
    {
        if (!await db.Scans.AnyAsync(scan => scan.Id == scanId && scan.Status == ScanStatus.Completed, cancellationToken))
        {
            return null;
        }

        var previous = await PreviousAsync(db, scanId, cancellationToken);
        var result = previous is { } earlier ? await CompareAsync(db, earlier, scanId, cancellationToken) : null;

        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        await db.ScanChanges.Where(change => change.ScanId == scanId).ExecuteDeleteAsync(cancellationToken);
        if (result is not null)
        {
            db.ScanChanges.AddRange(result.Changes.Select(change => new ScanChange { ScanId = scanId, IssueId = change.Key, Kind = change.Value }));
            await db.SaveChangesAsync(cancellationToken);
            db.ChangeTracker.Clear();
        }

        await db.Scans
            .Where(scan => scan.Id == scanId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(scan => scan.ComparedScanId, result == null ? null : result.EarlierScanId)
                .SetProperty(scan => scan.ComparedPageCount, result == null ? null : result.CommonPageCount)
                .SetProperty(scan => scan.ComparedAt, DateTimeOffset.UtcNow), cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// Compares two scans of one project; the one created first is taken as the earlier. Returns null when either
    /// scan does not exist or they belong to different projects.
    /// </summary>
    public static async Task<Result?> CompareAsync(EqlioDbContext db, Guid firstId, Guid secondId, CancellationToken cancellationToken = default)
    {
        var scans = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.Id == firstId || scan.Id == secondId)
            .Select(scan => new ScanFacts(scan.Id, scan.ProjectId, scan.CreatedAt, scan.EngineVersion, scan.Settings.WcagVersion, scan.Settings.WcagLevel))
            .ToListAsync(cancellationToken);
        if (scans.Count != 2 || scans[0].ProjectId != scans[1].ProjectId)
        {
            return null;
        }

        var earlier = scans.OrderBy(scan => scan.CreatedAt).ThenBy(scan => scan.Id).First();
        var later = scans.First(scan => scan != earlier);

        var earlierPages = await CheckedPagesAsync(db, earlier.Id, cancellationToken);
        var laterPages = await CheckedPagesAsync(db, later.Id, cancellationToken);
        var earlierAt = ViewportsByKey(earlierPages.Values);
        var laterAt = ViewportsByKey(laterPages.Values);
        var commonPages = laterPages.Values.Count(page => page.Keys.Any(earlierAt.ContainsKey));

        var earlierRules = await RulesAsync(db, earlier, cancellationToken);
        var laterRules = await RulesAsync(db, later, cancellationToken);

        var earlierFound = await OccurrencesAsync(db, earlier.Id, cancellationToken);
        var laterFound = await OccurrencesAsync(db, later.Id, cancellationToken);

        var changes = new Dictionary<long, ScanChangeKind>();
        var appeared = new List<long>();
        foreach (var (issueId, occurrences) in laterFound)
        {
            if (earlierFound.ContainsKey(issueId))
            {
                changes[issueId] = ScanChangeKind.Recurring;
                continue;
            }

            // Only where the earlier scan looked: a page it checked, at one of the same screen sizes, with the rule run.
            var seeable = occurrences.Any(o => Runs(earlierRules, o.RuleId)
                && o.PageId is { } pageId
                && laterPages.TryGetValue(pageId, out var page)
                && page.Keys.Any(key => earlierAt.TryGetValue(key, out var viewports) && viewports.Overlaps(o.Viewports)));
            if (seeable)
            {
                appeared.Add(issueId);
            }
        }

        foreach (var (issueId, occurrences) in earlierFound)
        {
            if (laterFound.ContainsKey(issueId))
            {
                continue;
            }

            // Every page it was on was checked again, at every screen size it was found at, with the rule run.
            var gone = occurrences.All(o => Runs(laterRules, o.RuleId)
                && o.PageId is { } pageId
                && earlierPages.TryGetValue(pageId, out var page)
                && page.Keys.Any(key => laterAt.TryGetValue(key, out var viewports) && viewports.IsSupersetOf(o.Viewports)));
            if (gone)
            {
                changes[issueId] = ScanChangeKind.Fixed;
            }
        }

        if (appeared.Count > 0)
        {
            var ids = appeared.ToArray();
            var seenBefore = await db.ScanIssues
                .AsNoTracking()
                .Where(o => o.IssueId != null && ids.Contains(o.IssueId.Value))
                .Join(db.Scans, o => o.ScanId, scan => scan.Id, (o, scan) => new { IssueId = o.IssueId!.Value, scan.ProjectId, scan.CreatedAt })
                .Where(row => row.ProjectId == earlier.ProjectId && row.CreatedAt < earlier.CreatedAt)
                .Select(row => row.IssueId)
                .Distinct()
                .ToListAsync(cancellationToken);
            var back = seenBefore.ToHashSet();
            foreach (var issueId in appeared)
            {
                changes[issueId] = back.Contains(issueId) ? ScanChangeKind.Reopened : ScanChangeKind.New;
            }
        }

        return new Result(earlier.Id, later.Id, commonPages, changes);
    }

    private sealed record ScanFacts(Guid Id, Guid ProjectId, DateTimeOffset CreatedAt, string? EngineVersion, string WcagVersion, string WcagLevel);

    private sealed record CheckedPage(string[] Keys, string[] Viewports);

    private sealed record Occurrence(long? PageId, string RuleId, string[] Viewports);

    /// <summary>The scan's checked pages by id, with their address keys and the screen sizes they were checked at.</summary>
    private static async Task<Dictionary<long, CheckedPage>> CheckedPagesAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken)
    {
        var pages = await db.ScanPages
            .AsNoTracking()
            .Where(page => page.ScanId == scanId && page.Status == ScanPageStatus.Completed)
            .Select(page => new { page.Id, page.Url, page.FinalUrl, page.Viewports })
            .ToListAsync(cancellationToken);
        return pages.ToDictionary(page => page.Id, page => new CheckedPage([.. PageAddress.Keys(page.Url, page.FinalUrl)], page.Viewports));
    }

    private static Dictionary<string, HashSet<string>> ViewportsByKey(IEnumerable<CheckedPage> pages)
    {
        var byKey = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var page in pages)
        {
            foreach (var key in page.Keys)
            {
                if (!byKey.TryGetValue(key, out var viewports))
                {
                    byKey[key] = viewports = new HashSet<string>(StringComparer.Ordinal);
                }

                viewports.UnionWith(page.Viewports);
            }
        }

        return byKey;
    }

    /// <summary>The rules the scan ran, from its engine's rule catalog and its WCAG version and level; null when unknown.</summary>
    private static async Task<HashSet<string>?> RulesAsync(EqlioDbContext db, ScanFacts scan, CancellationToken cancellationToken)
    {
        if (scan.EngineVersion is null)
        {
            return null;
        }

        var rules = await db.EngineRules.AsNoTracking().Where(rule => rule.EngineVersion == scan.EngineVersion).ToListAsync(cancellationToken);
        return rules.Count == 0
            ? null
            : RuleSelection.Select(rules, scan.WcagVersion, scan.WcagLevel).ToHashSet(StringComparer.Ordinal);
    }

    private static bool Runs(HashSet<string>? rules, string ruleId) => rules is null || rules.Contains(ruleId);

    /// <summary>The scan's findings by issue.</summary>
    private static async Task<Dictionary<long, List<Occurrence>>> OccurrencesAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken)
    {
        var rows = await db.ScanIssues
            .AsNoTracking()
            .Where(o => o.ScanId == scanId && o.IssueId != null)
            .Select(o => new { IssueId = o.IssueId!.Value, o.PageId, o.RuleId, o.Viewports })
            .ToListAsync(cancellationToken);
        return rows
            .GroupBy(row => row.IssueId)
            .ToDictionary(group => group.Key, group => group.Select(row => new Occurrence(row.PageId, row.RuleId, row.Viewports)).ToList());
    }
}
