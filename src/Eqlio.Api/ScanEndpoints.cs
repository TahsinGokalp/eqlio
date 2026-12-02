using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

public static class ScanEndpoints
{
    public static void MapScanEndpoints(this IEndpointRouteBuilder app)
    {
        var scans = app.MapGroup("/api/scans");

        scans.MapPost("/", Create);
        scans.MapGet("/", List);
        scans.MapGet("/{id:guid}", Show);
    }

    private static async Task<IResult> Create(
        CreateScanRequest request,
        EqlioDbContext db,
        IBackgroundJobClient jobs,
        CancellationToken cancellationToken)
    {
        if (!ScanUrl.TryNormalize(request.Url, out var url))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["url"] = ["Enter a full http or https address."],
            });
        }

        var scan = new Scan { Id = Guid.CreateVersion7(), Url = url, CreatedAt = DateTimeOffset.UtcNow };
        db.Scans.Add(scan);
        await db.SaveChangesAsync(cancellationToken);

        jobs.Enqueue<IScanRunner>(runner => runner.RunAsync(scan.Id, CancellationToken.None));

        return Results.Created($"/api/scans/{scan.Id}", ScanSummary.From(scan, issueCount: 0));
    }

    private static async Task<IResult> List(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scans = await db.Scans
            .AsNoTracking()
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(scan => new { Scan = scan, IssueCount = scan.Issues.Count })
            .ToListAsync(cancellationToken);

        return Results.Ok(scans.Select(row => ScanSummary.From(row.Scan, row.IssueCount)));
    }

    private static async Task<IResult> Show(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Include(scan => scan.Issues.OrderBy(issue => issue.Id))
            .FirstOrDefaultAsync(scan => scan.Id == id, cancellationToken);

        return scan is null ? Results.NotFound() : Results.Ok(ScanDetail.From(scan));
    }
}

public record CreateScanRequest(string? Url);

public record ScanSummary(
    Guid Id,
    string Url,
    ScanStatus Status,
    string? PageTitle,
    string? Error,
    int IssueCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt)
{
    public static ScanSummary From(Scan scan, int issueCount) =>
        new(scan.Id, scan.Url, scan.Status, scan.PageTitle, scan.Error, issueCount, scan.CreatedAt, scan.FinishedAt);
}

public record ScanDetail(ScanSummary Summary, string? EngineVersion, IReadOnlyList<ScanIssueDto> Issues)
{
    public static ScanDetail From(Scan scan) =>
        new(
            ScanSummary.From(scan, scan.Issues.Count),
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
