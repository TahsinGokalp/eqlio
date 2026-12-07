using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Trackers;

/// <summary>Writes the issue to open in a tracker from what Eqlio knows about it.</summary>
public static class TicketBuilder
{
    private static readonly string[] Impacts = ["critical", "serious", "moderate", "minor"];

    /// <summary>
    /// The issue's title and body, labels and assignee. A scan issue is described by its occurrences in the scan that
    /// last found it; a manual one by what the person recorded. The screenshot is read only when
    /// <paramref name="withScreenshot"/> is set (the person chose it) and the connector can attach it.
    /// </summary>
    /// <returns>Null when the issue is gone.</returns>
    public static async Task<TrackerTicket?> BuildAsync(
        EqlioDbContext db,
        EvidenceStore? evidence,
        long issueId,
        IssueTracker tracker,
        string? publicUrl,
        bool withScreenshot,
        CancellationToken cancellationToken)
    {
        var issue = await db.Issues.AsNoTracking().FirstOrDefaultAsync(i => i.Id == issueId, cancellationToken);
        if (issue is null)
        {
            return null;
        }

        var link = publicUrl is { Length: > 0 } root ? $"{root.TrimEnd('/')}/issues/{issue.Id}" : null;
        TicketContent content;
        string? impact;
        TrackerAttachment? screenshot = null;
        if (issue.Source == IssueSource.Manual)
        {
            impact = issue.Impact;
            var criterion = issue.Criterion is { } number ? WcagCatalog.Find(number) : null;
            var rule = issue.Title ?? "Accessibility issue";
            content = new TicketContent(
                TicketContent.ShortTitle(criterion is null ? rule : $"{rule} ({criterion.Number})"),
                rule,
                Issue.ManualRuleId,
                issue.Note,
                null,
                impact,
                false,
                criterion is null ? [] : [Criterion(criterion)],
                issue.PageUrl is { } page ? [page] : [],
                issue.PageUrl is null ? 0 : 1,
                issue.Selector,
                null,
                link);
        }
        else
        {
            var scanId = issue.LastScanId ?? await db.ScanIssues.Where(o => o.IssueId == issueId)
                .OrderByDescending(o => o.Id).Select(o => (Guid?)o.ScanId).FirstOrDefaultAsync(cancellationToken);
            var occurrences = await db.ScanIssues.AsNoTracking()
                .Where(o => o.IssueId == issueId && o.ScanId == scanId)
                .OrderBy(o => o.Id)
                .Select(o => new
                {
                    o.Help,
                    o.Description,
                    o.HelpUrl,
                    o.Impact,
                    o.Tags,
                    o.Selector,
                    o.Html,
                    o.ScreenshotPath,
                    Url = db.ScanPages.Where(p => p.Id == o.PageId).Select(p => p.Url).FirstOrDefault(),
                })
                .ToListAsync(cancellationToken);
            var first = occurrences.FirstOrDefault();
            impact = occurrences.Select(o => o.Impact).OrderBy(i => Array.IndexOf(Impacts, i) is var rank and >= 0 ? rank : Impacts.Length).FirstOrDefault();
            var pages = occurrences.Select(o => o.Url).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
            var criteria = occurrences.SelectMany(o => o.Tags).Distinct()
                .Select(WcagCatalog.FromTag).OfType<WcagCriterion>()
                .OrderBy(c => c.Number, StringComparer.Ordinal)
                .Select(Criterion)
                .ToList();
            var rule = first?.Help ?? issue.RuleId;
            var path = pages.Count > 0 && Uri.TryCreate(pages[0], UriKind.Absolute, out var uri) ? uri.PathAndQuery : null;
            var html = first?.Html is { } markup ? (markup.Length > TicketContent.HtmlMaxLength ? markup[..TicketContent.HtmlMaxLength] + "…" : markup) : null;

            if (withScreenshot && evidence is not null &&
                occurrences.Select(o => o.ScreenshotPath).FirstOrDefault(p => p is not null) is { } relative &&
                evidence.Resolve(relative) is { } file && File.Exists(file))
            {
                screenshot = new TrackerAttachment($"eqlio-issue-{issue.Id}.webp", EvidenceStore.ContentType, await File.ReadAllBytesAsync(file, cancellationToken));
            }

            content = new TicketContent(
                TicketContent.ShortTitle($"{rule} ({issue.RuleId})" + (path is null ? string.Empty : $" on {path}")),
                rule,
                issue.RuleId,
                first?.Description,
                first?.HelpUrl,
                impact,
                issue.Kind == ScanIssueKind.NeedsReview,
                criteria,
                pages.Take(TicketContent.MaxPages).ToList(),
                pages.Count,
                first?.Selector,
                html,
                link,
                screenshot is not null);
        }

        var labels = new List<string>(tracker.Labels);
        if (tracker.SeverityLabels && impact is not null)
        {
            labels.Add("a11y:" + impact);
        }

        var assignee = issue.AssigneeId is { } assigneeId
            ? tracker.Assignees.FirstOrDefault(a => a.UserId == assigneeId)?.External
            : null;
        return new TrackerTicket(content, labels.Distinct(StringComparer.Ordinal).ToList(), assignee, screenshot);
    }

    private static TicketCriterion Criterion(WcagCriterion criterion) =>
        new(criterion.Number, criterion.Names.GetValueOrDefault("en") ?? criterion.Number, criterion.Level);
}
