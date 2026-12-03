using System.Linq.Expressions;
using Eqlio.Core.Scoring;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Wcag;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

public static class ScanEndpoints
{
    /// <summary>Scans are read and cancelled here; they are started under a project (see the project endpoints).</summary>
    public static void MapScanEndpoints(this RouteGroupBuilder api)
    {
        var scans = api.MapGroup("/scans").WithTags("Scans");

        scans.MapGet("/", List)
            .WithSummary("The 50 most recent scans of all projects")
            .Produces<IReadOnlyList<ScanSummary>>();
        scans.MapGet("/{id:guid}", Show)
            .WithSummary("One scan with its screen sizes, pages and issues")
            .Produces<ScanDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapPost("/{id:guid}/cancel", Cancel)
            .WithSummary("Stop a waiting or running scan")
            .Produces<ScanSummary>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        scans.MapDelete("/{id:guid}", Delete)
            .WithSummary("Delete a scan with its pages, issues and screenshots")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/issues/{issueId:long}/screenshot", IssueScreenshot)
            .WithSummary("The framed screenshot of an issue's element")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/pages/{pageId:long}/screenshot", PageScreenshot)
            .WithSummary("The whole-page screenshot of a page")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>Deletes a scan with its pages, issues and screenshots. A running scan stops when its worker notices.</summary>
    private static async Task<IResult> Delete(Guid id, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var projectId = await db.Scans.Where(scan => scan.Id == id).Select(scan => (Guid?)scan.ProjectId).FirstOrDefaultAsync(cancellationToken);
        var deleted = await db.Scans.Where(scan => scan.Id == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        // Issues last found by the deleted scan now point at the latest remaining scan that found them.
        await db.Issues
            .Where(issue => issue.ProjectId == projectId && issue.LastScanId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(issue => issue.LastScanId, issue => db.ScanIssues
                .Where(o => o.IssueId == issue.Id)
                .Join(db.Scans, o => o.ScanId, scan => scan.Id, (o, scan) => scan)
                .OrderByDescending(scan => scan.CreatedAt)
                .Select(scan => (Guid?)scan.Id)
                .FirstOrDefault()), cancellationToken);

        evidence.DeleteScan(id);
        return Results.NoContent();
    }

    /// <summary>The framed screenshot of an issue's element.</summary>
    private static async Task<IResult> IssueScreenshot(
        Guid id, long issueId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.ScanIssues
            .AsNoTracking()
            .Where(issue => issue.Id == issueId && issue.ScanId == id)
            .Select(issue => issue.ScreenshotPath)
            .FirstOrDefaultAsync(cancellationToken);
        return Screenshot(evidence, path);
    }

    /// <summary>The screenshot of a whole page, when the scan took one.</summary>
    private static async Task<IResult> PageScreenshot(
        Guid id, long pageId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.ScanPages
            .AsNoTracking()
            .Where(page => page.Id == pageId && page.ScanId == id)
            .Select(page => page.ScreenshotPath)
            .FirstOrDefaultAsync(cancellationToken);
        return Screenshot(evidence, path);
    }

    private static IResult Screenshot(EvidenceStore evidence, string? path)
    {
        if (evidence.Resolve(path) is not { } file || !File.Exists(file))
        {
            return Results.NotFound();
        }

        // Screenshots never change once stored; they are private to signed-in users.
        return new PrivateCache(Results.File(file, EvidenceStore.ContentType, lastModified: File.GetLastWriteTimeUtc(file)));
    }

    /// <summary>Lets the browser keep a screenshot for a day, but never a shared cache.</summary>
    private sealed class PrivateCache(IResult inner) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.Headers.CacheControl = "private, max-age=86400";
            httpContext.Response.Headers.XContentTypeOptions = "nosniff";
            return inner.ExecuteAsync(httpContext);
        }
    }

    private static async Task<IResult> List(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Scans
            .AsNoTracking()
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(ScanRow.Projection)
            .ToListAsync(cancellationToken);

        var scores = await ScoreQuery.ForScansAsync(db, [.. rows.Select(row => row.Scan.Id)], cancellationToken);
        return Results.Ok(rows.Select(row => row.ToSummary(scores[row.Scan.Id])));
    }

    /// <param name="lang">The language of the success criterion names: <c>en</c> (default), <c>tr</c> or <c>de</c>.</param>
    private static async Task<IResult> Show(Guid id, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var row = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.Id == id)
            .Select(ScanRow.Projection)
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return Results.NotFound();
        }

        var pages = await db.ScanPages
            .AsNoTracking()
            .Where(page => page.ScanId == id)
            .OrderBy(page => page.Sequence)
            .Select(page => new ScanPageDto(
                page.Id,
                page.Url,
                page.FinalUrl,
                page.Status,
                page.Reason,
                page.HttpStatus,
                page.Title,
                page.Error,
                page.Problem,
                page.ViewportProblems,
                page.Depth,
                page.Viewports,
                page.Issues.Count(issue => issue.Kind == ScanIssueKind.Violation),
                page.ScreenshotPath != null))
            .ToListAsync(cancellationToken);

        var rows = await db.ScanIssues
            .AsNoTracking()
            .Where(issue => issue.ScanId == id)
            .OrderBy(issue => issue.Id)
            .Select(issue => new
            {
                issue.Id,
                issue.PageId,
                issue.IssueId,
                issue.Kind,
                issue.RuleId,
                issue.Impact,
                issue.Help,
                issue.Description,
                issue.HelpUrl,
                issue.Tags,
                issue.Viewports,
                issue.Selector,
                issue.Html,
                HasScreenshot = issue.ScreenshotPath != null,
                issue.ScreenshotSkip,
                Criteria = issue.EngineRule == null ? null : issue.EngineRule.Criteria,
                BestPractice = issue.EngineRule == null ? (bool?)null : issue.EngineRule.BestPractice,
            })
            .ToListAsync(cancellationToken);

        var language = CriterionDto.Language(lang);
        var issues = rows.Select(issue =>
        {
            // Issues stored before the rule catalog existed carry the engine's tags instead.
            var numbers = issue.Criteria ?? [.. issue.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
            return new ScanIssueDto(
                issue.Id,
                issue.PageId,
                issue.IssueId,
                issue.Kind,
                issue.RuleId,
                issue.Impact,
                issue.Help,
                issue.Description,
                issue.HelpUrl,
                issue.BestPractice ?? issue.Tags.Contains("best-practice"),
                CriterionDto.For(numbers, language),
                issue.Viewports,
                issue.Selector,
                issue.Html,
                issue.HasScreenshot,
                issue.ScreenshotSkip);
        }).ToList();

        var viewports = ProjectRules.OrderViewports(row.Scan.Settings.Viewports);
        var scores = await ScoreQuery.ForScansAsync(db, [id], cancellationToken);
        return Results.Ok(new ScanDetail(row.ToSummary(scores[id]), row.Scan.EngineVersion, viewports, pages, issues));
    }

    /// <summary>
    /// Stops a waiting or running scan. A waiting scan stops at once; a running one within a few seconds, keeping
    /// the pages checked so far.
    /// </summary>
    private static async Task<IResult> Cancel(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.AsNoTracking().FirstOrDefaultAsync(scan => scan.Id == id, cancellationToken);
        if (scan is null)
        {
            return Results.NotFound();
        }

        if (scan.IsFinished)
        {
            return Results.Conflict();
        }

        // The worker only claims a scan that has no cancel request, so a waiting scan can be closed here.
        var flagged = await db.Scans
            .Where(s => s.Id == id && (s.Status == ScanStatus.Pending || s.Status == ScanStatus.Running))
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.CancelRequested, true), cancellationToken);
        if (flagged == 0)
        {
            return Results.Conflict();
        }

        var closed = await db.Scans
            .Where(s => s.Id == id && s.Status == ScanStatus.Pending)
            .Select(s => s.Id)
            .AnyAsync(cancellationToken);
        if (closed)
        {
            await ScanStore.FinishStoppedAsync(db, id, ScanStatus.Cancelled, null);
        }

        var row = await db.Scans.AsNoTracking().Where(s => s.Id == id).Select(ScanRow.Projection).FirstAsync(cancellationToken);
        return Results.Accepted($"/api/scans/{id}", row.ToSummary());
    }
}

/// <summary>A scan with its project and counts, read in one query.</summary>
public sealed record ScanRow(Scan Scan, Project Project, int IssueCount, int NeedsReviewCount, int PageCount, int PagesDone)
{
    public static readonly Expression<Func<Scan, ScanRow>> Projection = scan => new ScanRow(
        scan,
        scan.Project!,
        scan.Issues.Count(issue => issue.Kind == ScanIssueKind.Violation),
        scan.Issues.Count(issue => issue.Kind == ScanIssueKind.NeedsReview),
        scan.Pages.Count(page => page.Reason != ScanPageReason.Robots),
        scan.Pages.Count(page => page.Reason != ScanPageReason.Robots &&
                                 page.Status != ScanPageStatus.Queued && page.Status != ScanPageStatus.Running));

    public ScanSummary ToSummary(ScanScore? score = null) =>
        ScanSummary.From(Scan, Project, IssueCount, NeedsReviewCount, PageCount, PagesDone, score);
}

/// <param name="IssueCount">Elements that failed a rule.</param>
/// <param name="NeedsReviewCount">Elements the engine could not decide on, which a person needs to check.</param>
/// <param name="PageCount">Pages found so far that the scan visits (pages left out by robots.txt are not counted).</param>
/// <param name="PagesDone">Of those, the pages that have been visited.</param>
/// <param name="Error">Why the scan failed or was interrupted, in English; kept for older clients.</param>
/// <param name="Problem">Why the scan failed or was interrupted, as a code and values to show in any language; empty for scans that ended before codes were stored.</param>
/// <param name="Score">The accessibility score and the issue counts by severity (see <c>docs/score.md</c>); left out where a list does not carry it.</param>
public record ScanSummary(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Url,
    ScanMode Mode,
    ScanStatus Status,
    string? PageTitle,
    string? Error,
    ScanProblem? Problem,
    int IssueCount,
    int NeedsReviewCount,
    int PageCount,
    int PagesDone,
    bool LimitReached,
    bool CancelRequested,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    ScanScore? Score = null)
{
    public static ScanSummary From(
        Scan scan, Project project, int issueCount, int needsReviewCount, int pageCount, int pagesDone, ScanScore? score = null) =>
        new(
            scan.Id,
            project.Id,
            project.Name,
            scan.Url,
            scan.Mode,
            scan.Status,
            scan.PageTitle,
            scan.Error,
            scan.Problem,
            issueCount,
            needsReviewCount,
            pageCount,
            pagesDone,
            scan.LimitReached,
            scan.CancelRequested,
            scan.CreatedAt,
            scan.FinishedAt,
            score);
}

/// <param name="Viewports">The viewports the scan checks each page in, in check order.</param>
public record ScanDetail(
    ScanSummary Summary,
    string? EngineVersion,
    IReadOnlyList<string> Viewports,
    IReadOnlyList<ScanPageDto> Pages,
    IReadOnlyList<ScanIssueDto> Issues);

/// <param name="Error">Why the page failed or was skipped, or the viewports it was not checked in, in English; kept for older clients.</param>
/// <param name="Problem">Why the page failed or was skipped, as a code and values to show in any language.</param>
/// <param name="ViewportProblems">For a checked page, the viewports it could not be checked in, and why.</param>
/// <param name="Viewports">The viewports the page was checked in; empty until it is checked.</param>
/// <param name="HasScreenshot">A full-page screenshot is at <c>/api/scans/{scan}/pages/{id}/screenshot</c>.</param>
public record ScanPageDto(
    long Id,
    string Url,
    string? FinalUrl,
    ScanPageStatus Status,
    ScanPageReason? Reason,
    int? HttpStatus,
    string? Title,
    string? Error,
    ScanProblem? Problem,
    IReadOnlyList<ViewportProblem>? ViewportProblems,
    int Depth,
    IReadOnlyList<string> Viewports,
    int IssueCount,
    bool HasScreenshot);

/// <param name="Id">The finding: one element on one page, an occurrence of the issue <paramref name="IssueId"/>.</param>
/// <param name="IssueId">The project's issue (the same rule on the same element on any page and in any scan); empty for findings stored before issues were grouped. See <c>GET /api/scans/{id}/issue-groups</c>.</param>
/// <param name="Kind"><c>violation</c> when the element failed the rule, <c>needsReview</c> when the engine could not decide.</param>
/// <param name="BestPractice">The rule checks good practice that no success criterion requires.</param>
/// <param name="Criteria">The WCAG success criteria the rule checks; empty for best practices.</param>
/// <param name="Viewports">The viewports the element failed the rule in.</param>
/// <param name="HasScreenshot">A framed screenshot of the element is at <c>/api/scans/{scan}/issues/{id}/screenshot</c>.</param>
/// <param name="ScreenshotSkip">Why there is no screenshot; null when there is one or for issues stored before screenshots.</param>
public record ScanIssueDto(
    long Id,
    long? PageId,
    long? IssueId,
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    string? Selector,
    string? Html,
    bool HasScreenshot,
    ScreenshotSkip? ScreenshotSkip);
