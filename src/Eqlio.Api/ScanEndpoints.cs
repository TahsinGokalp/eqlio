using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

public static class ScanEndpoints
{
    /// <summary>Scans are read here; they are started under a project (see the project endpoints).</summary>
    public static void MapScanEndpoints(this RouteGroupBuilder api)
    {
        var scans = api.MapGroup("/scans");

        scans.MapGet("/", List);
        scans.MapGet("/{id:guid}", Show);
    }

    private static async Task<IResult> List(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scans = await db.Scans
            .AsNoTracking()
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(scan => new { Scan = scan, scan.Project, IssueCount = scan.Issues.Count })
            .ToListAsync(cancellationToken);

        return Results.Ok(scans.Select(row => ScanSummary.From(row.Scan, row.Project!, row.IssueCount)));
    }

    private static async Task<IResult> Show(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Include(scan => scan.Project)
            .Include(scan => scan.Issues.OrderBy(issue => issue.Id))
            .FirstOrDefaultAsync(scan => scan.Id == id, cancellationToken);

        return scan is null ? Results.NotFound() : Results.Ok(ScanDetail.From(scan));
    }
}

public record ScanSummary(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Url,
    ScanStatus Status,
    string? PageTitle,
    string? Error,
    int IssueCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt)
{
    public static ScanSummary From(Scan scan, Project project, int issueCount) =>
        new(scan.Id, project.Id, project.Name, scan.Url, scan.Status, scan.PageTitle, scan.Error, issueCount, scan.CreatedAt, scan.FinishedAt);
}

public record ScanDetail(ScanSummary Summary, string? EngineVersion, IReadOnlyList<ScanIssueDto> Issues)
{
    public static ScanDetail From(Scan scan) =>
        new(
            ScanSummary.From(scan, scan.Project!, scan.Issues.Count),
            scan.EngineVersion,
            [.. scan.Issues.Select(issue => new ScanIssueDto(
                issue.RuleId,
                issue.Impact,
                issue.Help,
                issue.Description,
                issue.HelpUrl,
                issue.Tags,
                issue.Selector,
                issue.Html))]);
}

public record ScanIssueDto(
    string RuleId,
    string Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    string[] Tags,
    string? Selector,
    string? Html);
