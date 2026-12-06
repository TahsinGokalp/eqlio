using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>Scan reports: asked for here, built by the worker, downloaded as HTML or PDF once ready.</summary>
public static class ReportEndpoints
{
    /// <summary>Reports listed for a scan, newest first.</summary>
    public const int ListLimit = 20;

    public static void MapReportEndpoints(this RouteGroupBuilder api)
    {
        var tagged = api.MapGroup("").WithTags("Reports");
        tagged.MapGet("/scans/{id:guid}/reports", List)
            .WithSummary("The scan's latest reports and the project's report language")
            .Produces<ReportList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        tagged.MapPost("/scans/{id:guid}/reports", Create)
            .WithSummary("Queue a report of a finished scan")
            .Produces<ReportDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);

        var reports = tagged.MapGroup("/reports");
        reports.MapGet("/{id:guid}", Show)
            .WithSummary("One report and its status")
            .Produces<ReportDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapGet("/{id:guid}/html", Html)
            .WithSummary("Download a ready report as HTML")
            .Produces(StatusCodes.Status200OK, contentType: "text/html")
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapGet("/{id:guid}/pdf", Pdf)
            .WithSummary("Download a ready report as PDF")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapDelete("/{id:guid}", Delete)
            .WithSummary("Delete a report and its files")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The scan's reports, and the project's report language to suggest for a new one.</summary>
    private static async Task<IResult> List(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new { s.Project!.DefaultLanguage })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return Results.NotFound();
        }

        var reports = await db.ScanReports
            .AsNoTracking()
            .Where(r => r.ScanId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Take(ListLimit)
            .ToListAsync(cancellationToken);
        return Results.Ok(new ReportList(scan.DefaultLanguage, [.. reports.Select(ReportDto.From)]));
    }

    /// <summary>
    /// Queues a report of a finished scan in <c>lang</c> (the project's report language by default), in full or as a
    /// summary. While a report of the scan in that language and detail is waiting or being built, that one is answered
    /// instead of a second. The installation's address (<c>PublicUrl</c>, or the address the request came to) is kept
    /// with the report for links to the rules' help pages.
    /// </summary>
    private static async Task<IResult> Create(
        Guid id,
        CreateReportRequest? request,
        EqlioDbContext db,
        IReportQueue queue,
        TimeProvider time,
        PublicAddress publicAddress,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new { s.Status, s.Project!.DefaultLanguage })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return Results.NotFound();
        }

        var language = request?.Lang ?? scan.DefaultLanguage;
        if (!ProjectRules.Languages.Contains(language))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lang"] = [$"Choose one of: {string.Join(", ", ProjectRules.Languages)}."],
            });
        }

        ReportDetail detail;
        switch (request?.Detail)
        {
            case null or "full":
                detail = ReportDetail.Full;
                break;
            case "summary":
                detail = ReportDetail.Summary;
                break;
            default:
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["detail"] = ["Choose one of: full, summary."],
                });
        }

        if (scan.Status is ScanStatus.Pending or ScanStatus.Running)
        {
            return Results.Conflict(new { code = "scanNotFinished" });
        }

        var includeSummary = request?.IncludeSummary == true;
        if (includeSummary && !await db.ScanSummaries.AnyAsync(s => s.ScanId == id && s.Language == language, cancellationToken))
        {
            return Results.Conflict(new { code = "noSummary" });
        }

        var waiting = await db.ScanReports
            .AsNoTracking()
            .Where(r => r.ScanId == id && r.Language == language && r.Detail == detail && r.IncludeSummary == includeSummary &&
                        (r.Status == ScanReportStatus.Pending || r.Status == ScanReportStatus.Running))
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (waiting is not null)
        {
            return Results.Accepted($"/api/reports/{waiting.Id}", ReportDto.From(waiting));
        }

        var report = new ScanReport
        {
            Id = Guid.CreateVersion7(),
            ScanId = id,
            Language = language,
            Detail = detail,
            IncludeSummary = includeSummary,
            InstallationUrl = InstallationUrl(publicAddress, http.Request),
            CreatedAt = time.GetUtcNow(),
        };
        db.ScanReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);
        queue.Enqueue(report.Id);
        return Results.Accepted($"/api/reports/{report.Id}", ReportDto.From(report));
    }

    /// <summary>
    /// The <c>PublicUrl</c> setting, or the scheme and host the request came to (behind a trusted reverse proxy, the
    /// forwarded ones); null when that is not a usable address.
    /// </summary>
    internal static string? InstallationUrl(PublicAddress publicAddress, HttpRequest request)
    {
        if (publicAddress.Url is { } configured)
        {
            return configured;
        }

        var origin = $"{request.Scheme}://{request.Host}";
        return request.Host.HasValue && origin.Length <= ScanReport.InstallationUrlMaxLength &&
               Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.AbsolutePath == "/" &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;
    }

    private static async Task<IResult> Show(Guid id, EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.ScanReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken) is { } report
            ? Results.Ok(ReportDto.From(report))
            : Results.NotFound();

    private static Task<IResult> Html(Guid id, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken) =>
        DownloadAsync(id, db, evidence, pdf: false, cancellationToken);

    private static Task<IResult> Pdf(Guid id, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken) =>
        DownloadAsync(id, db, evidence, pdf: true, cancellationToken);

    private static async Task<IResult> DownloadAsync(
        Guid id, EqlioDbContext db, EvidenceStore evidence, bool pdf, CancellationToken cancellationToken)
    {
        var report = await db.ScanReports
            .AsNoTracking()
            .Where(r => r.Id == id && r.Status == ScanReportStatus.Ready)
            .Join(db.Scans, r => r.ScanId, s => s.Id, (r, s) => new { r.HtmlPath, r.PdfPath, r.Language, s.Url, s.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (report is null || evidence.Resolve(pdf ? report.PdfPath : report.HtmlPath) is not { } file || !File.Exists(file))
        {
            return Results.NotFound();
        }

        var host = Uri.TryCreate(report.Url, UriKind.Absolute, out var uri) ? uri.Host : "site";
        var name = $"eqlio-report-{host}-{report.CreatedAt:yyyy-MM-dd}-{report.Language}.{(pdf ? "pdf" : "html")}";
        return new ReportFile(Results.File(file, pdf ? "application/pdf" : "text/html; charset=utf-8", name));
    }

    private static async Task<IResult> Delete(Guid id, HttpContext context, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var report = await db.ScanReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (report is null)
        {
            return Results.NotFound();
        }

        var projectId = await db.Scans.Where(scan => scan.Id == report.ScanId).Select(scan => (Guid?)scan.ProjectId).FirstOrDefaultAsync(cancellationToken);
        await db.ScanReports.Where(r => r.Id == id).ExecuteDeleteAsync(cancellationToken);
        db.Record(context, SecurityEventKind.ReportDeleted, projectId: projectId, recordType: "report", recordId: id.ToString(),
            changes: (Eqlio.Core.AuditLog.AuditChanges.Snapshot(new { report.ScanId }), null));
        await db.SaveChangesAsync(cancellationToken);
        evidence.Delete(report.HtmlPath);
        evidence.Delete(report.PdfPath);
        return Results.NoContent();
    }

    /// <summary>
    /// A report is downloaded, never shown inside the panel: it holds markup from the scanned site (as text), so it
    /// is also served with a policy that lets nothing load or run should a browser open it.
    /// </summary>
    internal sealed class ReportFile(IResult inner) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = "private, no-cache";
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
            return inner.ExecuteAsync(httpContext);
        }
    }
}

/// <param name="Lang"><c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>; the project's report language when left out.</param>
/// <param name="Detail">
/// <c>full</c> (the default) shows each issue with its affected pages and examples of elements; <c>summary</c> shows
/// each issue as one table row, for scans with many issues.
/// </param>
/// <param name="IncludeSummary">
/// Start the report with the scan's AI summary in the report's language, marked as written by AI; one must be stored
/// (<c>409 noSummary</c> otherwise).
/// </param>
public record CreateReportRequest(string? Lang, string? Detail = null, bool IncludeSummary = false);

/// <param name="DefaultLanguage">The project's report language, suggested for a new report.</param>
public record ReportList(string DefaultLanguage, IReadOnlyList<ReportDto> Items);

/// <param name="Status"><c>pending</c>, <c>running</c>, <c>ready</c> or <c>failed</c>.</param>
/// <param name="Detail"><c>full</c> or <c>summary</c>.</param>
/// <param name="IncludeSummary">The report starts with the scan's AI summary.</param>
/// <param name="IssueCount">The issues the report lists, once it is ready.</param>
/// <param name="HtmlMilliseconds">How long reading the results and writing the HTML took.</param>
/// <param name="PdfMilliseconds">How long printing the PDF took.</param>
public record ReportDto(
    Guid Id,
    Guid ScanId,
    string Language,
    ScanReportStatus Status,
    ReportDetail Detail,
    bool IncludeSummary,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    int? IssueCount,
    long? HtmlBytes,
    long? PdfBytes,
    int? HtmlMilliseconds,
    int? PdfMilliseconds)
{
    public static ReportDto From(ScanReport report) => new(
        report.Id,
        report.ScanId,
        report.Language,
        report.Status,
        report.Detail,
        report.IncludeSummary,
        report.CreatedAt,
        report.FinishedAt,
        report.IssueCount,
        report.HtmlBytes,
        report.PdfBytes,
        report.HtmlMilliseconds,
        report.PdfMilliseconds);
}
