using System.Linq.Expressions;
using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

public static class ScanEndpoints
{
    /// <summary>Scans are read and cancelled here; they are started under a project (see the project endpoints).</summary>
    public static void MapScanEndpoints(this RouteGroupBuilder api)
    {
        var scans = api.MapGroup("/scans");

        scans.MapGet("/", List);
        scans.MapGet("/{id:guid}", Show);
        scans.MapPost("/{id:guid}/cancel", Cancel);
    }

    private static async Task<IResult> List(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Scans
            .AsNoTracking()
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(ScanRow.Projection)
            .ToListAsync(cancellationToken);

        return Results.Ok(rows.Select(row => row.ToSummary()));
    }

    private static async Task<IResult> Show(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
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
                page.Depth,
                page.Issues.Count))
            .ToListAsync(cancellationToken);

        var issues = await db.ScanIssues
            .AsNoTracking()
            .Where(issue => issue.ScanId == id)
            .OrderBy(issue => issue.Id)
            .Select(issue => new ScanIssueDto(
                issue.PageId,
                issue.RuleId,
                issue.Impact,
                issue.Help,
                issue.Description,
                issue.HelpUrl,
                issue.Tags,
                issue.Selector,
                issue.Html))
            .ToListAsync(cancellationToken);

        return Results.Ok(new ScanDetail(row.ToSummary(), row.Scan.EngineVersion, pages, issues));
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
public sealed record ScanRow(Scan Scan, Project Project, int IssueCount, int PageCount, int PagesDone)
{
    public static readonly Expression<Func<Scan, ScanRow>> Projection = scan => new ScanRow(
        scan,
        scan.Project!,
        scan.Issues.Count,
        scan.Pages.Count(page => page.Reason != ScanPageReason.Robots),
        scan.Pages.Count(page => page.Reason != ScanPageReason.Robots &&
                                 page.Status != ScanPageStatus.Queued && page.Status != ScanPageStatus.Running));

    public ScanSummary ToSummary() => ScanSummary.From(Scan, Project, IssueCount, PageCount, PagesDone);
}

/// <param name="PageCount">Pages found so far that the scan visits (pages left out by robots.txt are not counted).</param>
/// <param name="PagesDone">Of those, the pages that have been visited.</param>
public record ScanSummary(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Url,
    ScanMode Mode,
    ScanStatus Status,
    string? PageTitle,
    string? Error,
    int IssueCount,
    int PageCount,
    int PagesDone,
    bool LimitReached,
    bool CancelRequested,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt)
{
    public static ScanSummary From(Scan scan, Project project, int issueCount, int pageCount, int pagesDone) =>
        new(
            scan.Id,
            project.Id,
            project.Name,
            scan.Url,
            scan.Mode,
            scan.Status,
            scan.PageTitle,
            scan.Error,
            issueCount,
            pageCount,
            pagesDone,
            scan.LimitReached,
            scan.CancelRequested,
            scan.CreatedAt,
            scan.FinishedAt);
}

public record ScanDetail(ScanSummary Summary, string? EngineVersion, IReadOnlyList<ScanPageDto> Pages, IReadOnlyList<ScanIssueDto> Issues);

public record ScanPageDto(
    long Id,
    string Url,
    string? FinalUrl,
    ScanPageStatus Status,
    ScanPageReason? Reason,
    int? HttpStatus,
    string? Title,
    string? Error,
    int Depth,
    int IssueCount);

public record ScanIssueDto(
    long? PageId,
    string RuleId,
    string Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    string[] Tags,
    string? Selector,
    string? Html);
