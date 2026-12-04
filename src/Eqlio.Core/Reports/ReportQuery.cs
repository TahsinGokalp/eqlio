using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Reports;

/// <summary>
/// Reads what a scan report shows. The report lists the same issues the score counts (failures on checked pages,
/// open or fixed, a person's "problem" decision included), and the failures of best-practice rules apart from them.
/// </summary>
public static class ReportQuery
{
    /// <summary>Elements shown for each issue.</summary>
    public const int SamplesPerIssue = 3;

    /// <summary>Markup of a sample element is cut to this many characters.</summary>
    public const int SampleHtmlLength = 1500;

    public static async Task<ReportData?> LoadAsync(
        EqlioDbContext db,
        Guid scanId,
        string language,
        DateTimeOffset createdAt,
        ReportDetail detail,
        string? installationUrl,
        CancellationToken cancellationToken)
    {
        var samplesPerIssue = detail == ReportDetail.Summary ? 0 : SamplesPerIssue;
        var scan = await db.Scans
            .AsNoTracking()
            .Where(s => s.Id == scanId)
            .Select(s => new { Scan = s, ProjectName = s.Project!.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return null;
        }

        var pages = await db.ScanPages
            .AsNoTracking()
            .Where(page => page.ScanId == scanId && page.Reason != ScanPageReason.Robots)
            .OrderBy(page => page.Sequence)
            .Select(page => new { page.Id, page.Url, page.Status, page.Reason, page.HttpStatus, page.Title, page.Error, page.Problem, page.Viewports, page.ViewportProblems })
            .ToListAsync(cancellationToken);
        var checkedPages = pages.Where(page => page.Status == ScanPageStatus.Completed).ToDictionary(page => page.Id);
        var pageOrder = pages.Select((page, index) => (page.Id, index)).ToDictionary(p => p.Id, p => p.index);

        // Failures on checked pages; the occurrences themselves are small, the markup is read for the samples only.
        var occurrences = await db.ScanIssues
            .AsNoTracking()
            .Where(o => o.ScanId == scanId && o.PageId != null)
            .Select(o => new
            {
                o.Id,
                o.IssueId,
                PageId = o.PageId!.Value,
                o.Kind,
                o.RuleId,
                o.Impact,
                o.Viewports,
                o.Tags,
                Status = o.Issue == null ? (IssueStatus?)null : o.Issue.Status,
                Review = o.Issue == null ? null : o.Issue.Review,
                Criteria = o.EngineRule == null ? null : o.EngineRule.Criteria,
                BestPractice = o.EngineRule == null ? (bool?)null : o.EngineRule.BestPractice,
            })
            .ToListAsync(cancellationToken);

        var onCheckedPages = occurrences.Where(o => checkedPages.ContainsKey(o.PageId)).ToList();
        var needsReview = onCheckedPages
            .Where(o => o.Kind == ScanIssueKind.NeedsReview)
            .Select(o => o.IssueId ?? -o.Id)
            .Distinct()
            .Count();
        var failures = onCheckedPages.Where(o => o.Kind == ScanIssueKind.Violation).ToList();
        var leftOut = failures
            .Where(o => o.Status is IssueStatus.Ignored or IssueStatus.FalsePositive)
            .Select(o => o.IssueId ?? -o.Id)
            .Distinct()
            .Count();
        var listed = failures.Where(o => o.Status is null or IssueStatus.Open or IssueStatus.Fixed).ToList();

        // One row per issue, as the score counts them; findings stored before grouping are an issue each.
        var groups = listed
            .GroupBy(o => o.IssueId ?? -o.Id)
            .Select(group =>
            {
                var first = group.MinBy(o => o.Id)!;
                var criteria = first.Criteria ??
                               [.. first.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
                return new
                {
                    Id = group.Key,
                    first.RuleId,
                    FirstOccurrence = first.Id,
                    Impact = group.Min(o => Severities.Parse(o.Impact)),
                    Criteria = criteria.OrderBy(n => n, Comparer<string>.Create(WcagCatalog.CompareNumbers)).ToList(),
                    BestPractice = first.BestPractice ?? first.Tags.Contains("best-practice"),
                    Pages = group.Select(o => o.PageId).Distinct().OrderBy(id => pageOrder[id]).ToList(),
                    Occurrences = group.Count(),
                    Viewports = ProjectRules.OrderViewports(group.SelectMany(o => o.Viewports)),
                    SampleIds = group.OrderBy(o => pageOrder[o.PageId]).ThenBy(o => o.Id).Take(samplesPerIssue).Select(o => o.Id).ToList(),
                };
            })
            .ToList();

        var score = (await ScoreQuery.ForScansAsync(db, [scanId], cancellationToken))[scanId];

        var sampleIds = groups.SelectMany(g => g.SampleIds).Concat(groups.Select(g => g.FirstOccurrence)).Distinct().ToList();
        var details = new Dictionary<long, (string? Selector, string? Html, string Help, string? Description, string? HelpUrl, string[] Viewports)>();
        foreach (var chunk in sampleIds.Chunk(1000))
        {
            var rows = await db.ScanIssues
                .AsNoTracking()
                .Where(o => chunk.Contains(o.Id))
                .Select(o => new
                {
                    o.Id,
                    o.Selector,
                    Html = o.Html == null ? null : o.Html.Substring(0, Math.Min(o.Html.Length, SampleHtmlLength + 1)),
                    Help = o.EngineRule == null ? o.Help : o.EngineRule.Help,
                    Description = o.EngineRule == null ? o.Description : o.EngineRule.Description,
                    HelpUrl = o.EngineRule == null ? o.HelpUrl : o.EngineRule.HelpUrl,
                    o.Viewports,
                })
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                details[row.Id] = (row.Selector, row.Html, row.Help, row.Description, row.HelpUrl, row.Viewports);
            }
        }

        var issueCounts = new Dictionary<long, int>();
        var pageOf = listed.ToDictionary(o => o.Id, o => o.PageId);
        var issues = groups
            .Select(g =>
            {
                var rule = details[g.FirstOccurrence];
                foreach (var page in g.Pages)
                {
                    issueCounts[page] = issueCounts.GetValueOrDefault(page) + 1;
                }

                return (g.BestPractice, new ReportIssue(
                    g.Id,
                    g.RuleId,
                    g.Impact,
                    rule.Help,
                    rule.Description,
                    rule.HelpUrl,
                    g.Criteria,
                    [.. g.Pages.Select(id => checkedPages[id].Url)],
                    g.Occurrences,
                    g.Viewports,
                    [.. g.SampleIds.Select(id =>
                    {
                        var sample = details[id];
                        var pageId = pageOf[id];
                        return new ReportElement(
                            checkedPages[pageId].Url,
                            sample.Selector,
                            Cut(sample.Html),
                            ProjectRules.OrderViewports(sample.Viewports));
                    })]));
            })
            .ToList();

        static IOrderedEnumerable<ReportIssue> Ordered(IEnumerable<ReportIssue> list) => list
            .OrderBy(issue => issue.Impact)
            .ThenByDescending(issue => issue.PageUrls.Count)
            .ThenBy(issue => issue.RuleId, StringComparer.Ordinal)
            .ThenBy(issue => issue.Id);

        var settings = scan.Scan.Settings;
        var criteria = WcagCatalog.For(settings.WcagVersion, settings.WcagLevel).ToList();
        return new ReportData
        {
            Language = language,
            Detail = detail,
            InstallationUrl = installationUrl,
            ProjectName = scan.ProjectName,
            StartUrl = scan.Scan.Url,
            Mode = scan.Scan.Mode,
            Status = scan.Scan.Status,
            WcagVersion = settings.WcagVersion,
            WcagLevel = settings.WcagLevel,
            Viewports = ProjectRules.OrderViewports(settings.Viewports),
            EngineVersion = scan.Scan.EngineVersion,
            LimitReached = scan.Scan.LimitReached,
            ScanStartedAt = scan.Scan.StartedAt ?? scan.Scan.CreatedAt,
            ScanFinishedAt = scan.Scan.FinishedAt,
            CreatedAt = createdAt,
            Score = score,
            Pages = [.. pages.Select(page => new ReportPage(
                page.Url, page.Status, page.Reason, page.HttpStatus, page.Title, issueCounts.GetValueOrDefault(page.Id),
                page.Error, page.Problem, page.Viewports, page.ViewportProblems))],
            Issues = [.. Ordered(issues.Where(i => !i.Item1).Select(i => i.Item2))],
            BestPractices = [.. Ordered(issues.Where(i => i.Item1).Select(i => i.Item2))],
            NeedsReviewCount = needsReview,
            LeftOutCount = leftOut,
            ManualCriteria = [.. criteria.Where(c => c.Automation == WcagAutomation.Manual)],
            PartialCriteriaCount = criteria.Count(c => c.Automation == WcagAutomation.Partial),
            Changes = await ChangesAsync(db, scan.Scan, cancellationToken),
        };
    }

    /// <summary>
    /// The counts of what changed since the completed scan before: as stored with the scan, or computed for a scan
    /// that finished before comparisons were stored. Empty for a scan that is not completed.
    /// </summary>
    private static async Task<ReportChanges?> ChangesAsync(EqlioDbContext db, Scan scan, CancellationToken cancellationToken)
    {
        if (scan.Status != ScanStatus.Completed)
        {
            return null;
        }

        if (scan.ComparedAt is not null)
        {
            if (scan.ComparedScanId is null && scan.ComparedPageCount is null)
            {
                return ReportChanges.None;
            }

            var kinds = await db.ScanChanges.AsNoTracking().Where(c => c.ScanId == scan.Id).Select(c => c.Kind).ToListAsync(cancellationToken);
            var earlierAt = scan.ComparedScanId is { } earlierId
                ? await db.Scans.Where(s => s.Id == earlierId).Select(s => (DateTimeOffset?)(s.StartedAt ?? s.CreatedAt)).FirstOrDefaultAsync(cancellationToken)
                : null;
            return ReportChanges.From(earlierAt, scan.ComparedPageCount ?? 0, kinds);
        }

        if (await ScanComparison.PreviousAsync(db, scan.Id, cancellationToken) is not { } previous
            || await ScanComparison.CompareAsync(db, previous, scan.Id, cancellationToken) is not { } result)
        {
            return ReportChanges.None;
        }

        var previousAt = await db.Scans.Where(s => s.Id == previous).Select(s => (DateTimeOffset?)(s.StartedAt ?? s.CreatedAt)).FirstOrDefaultAsync(cancellationToken);
        return ReportChanges.From(previousAt, result.CommonPageCount, result.Changes.Values);
    }

    private static string? Cut(string? html) =>
        html is { Length: > SampleHtmlLength } ? html[..SampleHtmlLength] + "…" : html;
}
