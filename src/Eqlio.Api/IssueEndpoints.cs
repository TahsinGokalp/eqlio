using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>
/// Findings grouped by issue: the same rule failing on the same element (for example in a shared header) is one
/// issue with an occurrence on every page it is on.
/// </summary>
public static class IssueEndpoints
{
    /// <summary>How many affected pages an issue lists by name.</summary>
    public const int SamplePageCount = 5;

    public static void MapIssueEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/scans/{id:guid}/issue-groups", ScanGroups);
        api.MapGet("/projects/{id:guid}/issues", ProjectIssues);
    }

    /// <summary>The issues a scan found, most affected pages first.</summary>
    private static async Task<IResult> ScanGroups(Guid id, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Scans.AnyAsync(scan => scan.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var occurrences = await Occurrences(db, db.ScanIssues.Where(o => o.ScanId == id && o.IssueId != null))
            .ToListAsync(cancellationToken);
        return Results.Ok(Group(occurrences, CriterionDto.Language(lang)));
    }

    /// <summary>
    /// Every issue of a project with the pages it was found on in the latest scan that found it, most affected
    /// pages first.
    /// </summary>
    private static async Task<IResult> ProjectIssues(Guid id, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(project => project.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var occurrences = await Occurrences(db, db.ScanIssues.Where(o =>
                o.Issue != null && o.Issue.ProjectId == id && o.ScanId == o.Issue.LastScanId))
            .ToListAsync(cancellationToken);
        return Results.Ok(Group(occurrences, CriterionDto.Language(lang)));
    }

    private static IQueryable<OccurrenceRow> Occurrences(EqlioDbContext db, IQueryable<ScanIssue> query) =>
        from o in query
        join p in db.ScanPages on o.PageId equals p.Id into pages
        from page in pages.DefaultIfEmpty()
        select new OccurrenceRow(
            o.IssueId!.Value,
            o.ScanId,
            o.Kind,
            o.RuleId,
            o.Impact,
            o.Help,
            o.HelpUrl,
            o.Tags,
            o.EngineRule == null ? null : o.EngineRule.Criteria,
            o.EngineRule == null ? null : o.EngineRule.BestPractice,
            o.Viewports,
            o.PageId,
            page == null ? null : page.Url,
            o.Issue!.FirstSeenAt,
            o.Issue.LastSeenAt);

    private static List<IssueGroupDto> Group(List<OccurrenceRow> occurrences, string language) =>
    [
        .. occurrences
            .GroupBy(o => o.IssueId)
            .Select(group =>
            {
                var first = group.First();
                var pages = group
                    .Where(o => o.PageId is not null)
                    .GroupBy(o => o.PageId!.Value)
                    .Select(page => new IssuePageDto(page.Key, page.First().PageUrl ?? string.Empty))
                    .OrderBy(page => page.Url, StringComparer.Ordinal)
                    .ToList();
                var numbers = first.Criteria ?? [.. first.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
                return new IssueGroupDto(
                    group.Key,
                    first.ScanId,
                    first.Kind,
                    first.RuleId,
                    group.Select(o => o.Impact).MinBy(ImpactRank)!,
                    first.Help,
                    first.HelpUrl,
                    first.BestPractice ?? first.Tags.Contains("best-practice"),
                    CriterionDto.For(numbers, language),
                    [.. group.SelectMany(o => o.Viewports).Distinct().Order(StringComparer.Ordinal)],
                    group.Count(),
                    pages.Count,
                    [.. pages.Take(SamplePageCount)],
                    first.FirstSeenAt,
                    first.LastSeenAt);
            })
            .OrderByDescending(group => group.PageCount)
            .ThenBy(group => ImpactRank(group.Impact))
            .ThenBy(group => group.RuleId, StringComparer.Ordinal)
            .ThenBy(group => group.Id),
    ];

    private static int ImpactRank(string impact) => impact switch
    {
        "critical" => 0,
        "serious" => 1,
        "moderate" => 2,
        "minor" => 3,
        _ => 4,
    };

    private sealed record OccurrenceRow(
        long IssueId,
        Guid ScanId,
        ScanIssueKind Kind,
        string RuleId,
        string Impact,
        string Help,
        string? HelpUrl,
        string[] Tags,
        string[]? Criteria,
        bool? BestPractice,
        string[] Viewports,
        long? PageId,
        string? PageUrl,
        DateTimeOffset FirstSeenAt,
        DateTimeOffset LastSeenAt);
}

/// <summary>One issue with the pages it was found on.</summary>
/// <param name="Id">The project's issue; the findings of <c>GET /api/scans/{id}</c> carry it as <c>issueId</c>.</param>
/// <param name="ScanId">The scan the counts and pages come from.</param>
/// <param name="Impact">The most severe impact among its occurrences.</param>
/// <param name="Viewports">The viewports it was found in on any page.</param>
/// <param name="OccurrenceCount">Elements found, one per page and element (several on a page that repeats it).</param>
/// <param name="PageCount">Pages it was found on.</param>
/// <param name="SamplePages">Up to five of those pages, by address.</param>
/// <param name="FirstSeenAt">When any scan of the project found it first.</param>
/// <param name="LastSeenAt">When a scan of the project found it last.</param>
public record IssueGroupDto(
    long Id,
    Guid ScanId,
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    int OccurrenceCount,
    int PageCount,
    IReadOnlyList<IssuePageDto> SamplePages,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt);

public record IssuePageDto(long Id, string Url);
