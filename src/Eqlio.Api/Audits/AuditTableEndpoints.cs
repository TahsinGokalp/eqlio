using System.Globalization;
using System.Text;
using System.Text.Json;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Conformance;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Reports;
using Eqlio.Core.Statements;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Audits;

/// <summary>
/// The results of an audit by success criterion: the scan's finding, a person's result, the status and the evidence
/// side by side; as JSON, as a CSV or JSON download, and as an audit report built by the worker.
/// </summary>
public static class AuditTableEndpoints
{
    /// <summary>Reports listed for an audit, newest first.</summary>
    public const int ReportListLimit = 20;

    public static void MapAuditTableEndpoints(this RouteGroupBuilder api)
    {
        var audit = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}").WithTags("Audits");
        audit.MapGet("/table", Table)
            .WithSummary("Every success criterion of the audit with the automated result, the manual result, the status and the evidence")
            .Produces<AuditTable>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapGet("/table/export", Export)
            .WithSummary("Download the audit's results by criterion as CSV or JSON")
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapGet("/reports", ListReports)
            .WithSummary("The audit's latest reports and the project's report language; with statementId or conformanceReportId, that document's files")
            .Produces<AuditReportList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapPost("/reports", CreateReport)
            .WithSummary("Queue an audit report in a language: the results by criterion, the review report of the Turkish checklist (in Turkish), or the files of an accessibility statement")
            .Produces<AuditReportDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var reports = api.MapGroup("/audit-reports").WithTags("Audits");
        reports.MapGet("/{reportId:guid}", ShowReport)
            .WithSummary("One audit report and its status")
            .Produces<AuditReportDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapGet("/{reportId:guid}/html", (Guid reportId, EqlioDbContext db, EvidenceStore evidence, CancellationToken ct) =>
                DownloadAsync(reportId, db, evidence, pdf: false, ct))
            .WithSummary("Download a ready audit report as HTML")
            .Produces(StatusCodes.Status200OK, contentType: "text/html")
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapGet("/{reportId:guid}/pdf", (Guid reportId, EqlioDbContext db, EvidenceStore evidence, CancellationToken ct) =>
                DownloadAsync(reportId, db, evidence, pdf: true, ct))
            .WithSummary("Download a ready audit report as PDF")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapDelete("/{reportId:guid}", DeleteReport)
            .WithSummary("Delete an audit report and its files")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Table(Guid id, Guid auditId, string? lang, EqlioDbContext db, CancellationToken cancellationToken) =>
        await AuditTable.LoadAsync(db, auditId, id, CriterionDto.Language(lang), cancellationToken) is { } table
            ? Results.Ok(table)
            : Results.NotFound();

    /// <summary>
    /// The table as a download: <c>format=csv</c> or <c>json</c>; <c>lang</c> names the criteria and, for CSV, chooses
    /// the field separator unless <c>delimiter</c> (<c>comma</c>, <c>semicolon</c>) is given.
    /// </summary>
    private static async Task<IResult> Export(
        Guid id, Guid auditId, HttpRequest request, EqlioDbContext db, IOptions<JsonOptions> json, TimeProvider time,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var format = request.Query["format"].ToString();
        if (format is not ("csv" or "json"))
        {
            errors["format"] = ["Use csv or json."];
        }

        var delimiterName = request.Query["delimiter"].ToString();
        if (delimiterName is not ("" or "comma" or "semicolon"))
        {
            errors["delimiter"] = ["Use comma or semicolon."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var language = CriterionDto.Language(request.Query["lang"].ToString());
        if (await AuditTable.LoadAsync(db, auditId, id, language, cancellationToken) is not { } table)
        {
            return Results.NotFound();
        }

        var now = time.GetUtcNow();
        var name = $"eqlio-audit-{table.Date:yyyy-MM-dd}.{format}";
        if (format == "json")
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(
                new AuditTableExport(AuditTableExport.FormatName, AuditTableExport.CurrentVersion, now, language, table),
                json.Value.SerializerOptions);
            return new ExportFile(Results.File(body, IssueExportJson.ContentType, name));
        }

        var delimiter = delimiterName switch
        {
            "comma" => ',',
            "semicolon" => ';',
            _ => language == "en" ? ',' : ';',
        };
        var csv = new StringBuilder();
        csv.Append(IssueCsv.Row(AuditTableCsv.Header, delimiter));
        foreach (var row in table.Criteria)
        {
            csv.Append(IssueCsv.Row(AuditTableCsv.Cells(row, table.Pages.Count), delimiter));
        }

        // The byte order mark tells spreadsheets the file is UTF-8.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return new ExportFile(Results.File(bytes, IssueCsv.ContentType, name));
    }

    /// <summary>
    /// The audit's reports; with <paramref name="statementId"/> or <paramref name="conformanceReportId"/>, the files of
    /// that statement or conformance report only, otherwise neither's.
    /// </summary>
    private static async Task<IResult> ListReports(
        Guid id, Guid auditId, Guid? statementId, Guid? conformanceReportId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var language = await db.Audits.AsNoTracking()
            .Where(a => a.Id == auditId && a.ProjectId == id)
            .Join(db.Projects, a => a.ProjectId, p => p.Id, (a, p) => a.Standard == AuditStandard.Rgaa ? "fr" : p.DefaultLanguage)
            .FirstOrDefaultAsync(cancellationToken);
        if (language is null)
        {
            return Results.NotFound();
        }

        var reports = await db.AuditReports.AsNoTracking()
            .Where(r => r.AuditId == auditId &&
                        (statementId == null ? r.StatementId == null : r.StatementId == statementId) &&
                        (conformanceReportId == null ? r.ConformanceReportId == null : r.ConformanceReportId == conformanceReportId))
            .OrderByDescending(r => r.CreatedAt)
            .Take(ReportListLimit)
            .ToListAsync(cancellationToken);
        return Results.Ok(new AuditReportList(language, [.. reports.Select(AuditReportDto.From)]));
    }

    /// <summary>
    /// Queues a report of the audit in <c>lang</c> (the project's report language by default). While a report in that
    /// language is waiting or being built, that one is answered instead of a second. A report shows the audit as it is
    /// when the worker builds it.
    /// </summary>
    private static async Task<IResult> CreateReport(
        Guid id,
        Guid auditId,
        CreateAuditReportRequest? request,
        EqlioDbContext db,
        IAuditReportQueue queue,
        TimeProvider time,
        PublicAddress publicAddress,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking()
            .Where(a => a.Id == auditId && a.ProjectId == id)
            .Join(db.Projects, a => a.ProjectId, p => p.Id, (a, p) => new { p.DefaultLanguage, a.Standard })
            .FirstOrDefaultAsync(cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var kind = request?.Kind ?? AuditReportKind.Results;
        if (!Enum.IsDefined(kind))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["kind"] = ["Choose results, review, statement or conformance."] });
        }

        AccessibilityStatement? statement = null;
        if (kind == AuditReportKind.Statement)
        {
            statement = request?.StatementId is { } statementId
                ? await db.AccessibilityStatements.AsNoTracking().FirstOrDefaultAsync(s => s.Id == statementId && s.AuditId == auditId, cancellationToken)
                : null;
            if (statement is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["statementId"] = ["Name a statement of this audit."] });
            }

            if (request?.Lang is { } asked && asked != statement.Language)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["lang"] = ["The files are written in the statement's language."] });
            }

            // The files are what would be published; the mandatory content must be there first.
            var missing = StatementRules.Missing(statement.Template, statement.Content);
            if (missing.Count > 0)
            {
                return Results.Problem(
                    title: "The statement still lacks mandatory content.",
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = "incomplete", ["missing"] = missing });
            }
        }

        ConformanceReport? conformance = null;
        if (kind == AuditReportKind.Conformance)
        {
            conformance = request?.ConformanceReportId is { } conformanceId
                ? await db.ConformanceReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == conformanceId && r.AuditId == auditId, cancellationToken)
                : null;
            if (conformance is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["conformanceReportId"] = ["Name a conformance report of this audit."] });
            }

            if (request?.Lang is { } asked && asked != conformance.Language)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["lang"] = ["The files are written in the conformance report's language."] });
            }

            var view = (await ConformanceView.LoadAsync(db, conformance.Id, auditId, id, cancellationToken))!;
            if (view.Missing.Count > 0)
            {
                return Results.Problem(
                    title: "The conformance report still lacks mandatory content.",
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = "incomplete", ["missing"] = view.Missing, ["undecided"] = view.Undecided });
            }
        }

        if (kind == AuditReportKind.Review)
        {
            // The review report follows the Turkish checklist, which exists in Turkish only.
            if (audit.Standard != AuditStandard.TurkeyLevelA)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["kind"] = ["A review report is made for an audit against the Turkish checklist only."],
                });
            }

            if (request?.Lang is { } asked && asked != "tr")
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["lang"] = ["The review report is written in Turkish only."] });
            }
        }

        if (kind == AuditReportKind.Results && audit.Standard == AuditStandard.Rgaa && request?.Lang is { } french && french != "fr")
        {
            // The report of an audit under the RGAA follows the referential's French audit report.
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["lang"] = ["The report of an audit under the RGAA is written in French only."] });
        }

        var language = kind switch
        {
            AuditReportKind.Review => "tr",
            AuditReportKind.Results when audit.Standard == AuditStandard.Rgaa => "fr",
            AuditReportKind.Statement => statement!.Language,
            AuditReportKind.Conformance => conformance!.Language,
            _ => request?.Lang ?? audit.DefaultLanguage,
        };
        if (!ProjectRules.Languages.Contains(language))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lang"] = [$"Choose one of: {string.Join(", ", ProjectRules.Languages)}."],
            });
        }

        var statementKey = statement?.Id;
        var conformanceKey = conformance?.Id;
        var nameTesters = kind == AuditReportKind.Results && request?.NameTesters == true;
        var waiting = await db.AuditReports.AsNoTracking()
            .Where(r => r.AuditId == auditId && r.Language == language && r.Kind == kind && r.StatementId == statementKey && r.ConformanceReportId == conformanceKey &&
                        r.NameTesters == nameTesters &&
                        (r.Status == ScanReportStatus.Pending || r.Status == ScanReportStatus.Running))
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (waiting is not null)
        {
            return Results.Accepted($"/api/audit-reports/{waiting.Id}", AuditReportDto.From(waiting));
        }

        var report = new AuditReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = auditId,
            Kind = kind,
            StatementId = statement?.Id,
            ConformanceReportId = conformance?.Id,
            Language = language,
            NameTesters = nameTesters,
            InstallationUrl = ReportEndpoints.InstallationUrl(publicAddress, http.Request),
            CreatedAt = time.GetUtcNow(),
        };
        db.AuditReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);
        queue.Enqueue(report.Id);
        return Results.Accepted($"/api/audit-reports/{report.Id}", AuditReportDto.From(report));
    }

    private static async Task<IResult> ShowReport(Guid reportId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.AuditReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == reportId, cancellationToken) is { } report
            ? Results.Ok(AuditReportDto.From(report))
            : Results.NotFound();

    private static async Task<IResult> DownloadAsync(
        Guid reportId, EqlioDbContext db, EvidenceStore evidence, bool pdf, CancellationToken cancellationToken)
    {
        var report = await db.AuditReports.AsNoTracking()
            .Where(r => r.Id == reportId && r.Status == ScanReportStatus.Ready)
            .Join(db.Audits, r => r.AuditId, a => a.Id, (r, a) => new { r.HtmlPath, r.PdfPath, r.Language, r.Kind, a.Date, a.ProjectId })
            .Join(db.Projects, r => r.ProjectId, p => p.Id, (r, p) => new { r.HtmlPath, r.PdfPath, r.Language, r.Kind, r.Date, p.BaseUrl })
            .FirstOrDefaultAsync(cancellationToken);
        if (report is null || evidence.Resolve(pdf ? report.PdfPath : report.HtmlPath) is not { } file || !File.Exists(file))
        {
            return Results.NotFound();
        }

        var host = Uri.TryCreate(report.BaseUrl, UriKind.Absolute, out var uri) ? uri.Host : "site";
        var prefix = report.Kind switch
        {
            AuditReportKind.Review => "eqlio-review-report",
            AuditReportKind.Statement => "eqlio-accessibility-statement",
            AuditReportKind.Conformance => "eqlio-conformance-report",
            _ => "eqlio-audit-report",
        };
        var name = $"{prefix}-{host}-{report.Date:yyyy-MM-dd}-{report.Language}.{(pdf ? "pdf" : "html")}";
        return new ReportEndpoints.ReportFile(Results.File(file, pdf ? "application/pdf" : "text/html; charset=utf-8", name));
    }

    private static async Task<IResult> DeleteReport(Guid reportId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var report = await db.AuditReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == reportId, cancellationToken);
        if (report is null)
        {
            return Results.NotFound();
        }

        await db.AuditReports.Where(r => r.Id == reportId).ExecuteDeleteAsync(cancellationToken);
        evidence.Delete(report.HtmlPath);
        evidence.Delete(report.PdfPath);
        return Results.NoContent();
    }

    /// <summary>A download that may not be cached or shown inside the panel.</summary>
    private sealed class ExportFile(IResult inner) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = "private, no-store";
            headers.XContentTypeOptions = "nosniff";
            return inner.ExecuteAsync(httpContext);
        }
    }
}

/// <summary>The audit's table as a CSV file; <c>docs/audits.md</c> describes every column.</summary>
public static class AuditTableCsv
{
    public static readonly IReadOnlyList<string> Header =
    [
        "criterion", "name", "level", "version", "automation", "automated", "violations", "needs_review", "manual",
        "own_result", "pages_checked", "pages_failed", "sample_pages", "status", "note", "evidence_count", "evidence",
        "en301549_clause", "bitv_step", "rgaa_criterion", "rgaa_wcag",
    ];

    public static IReadOnlyList<string> Cells(AuditTableRow row, int samplePages) =>
    [
        row.Number,
        row.Name,
        row.Level,
        row.Version,
        JsonNamingPolicy.CamelCase.ConvertName(row.Automation.ToString()),
        JsonNamingPolicy.CamelCase.ConvertName(row.Automated.ToString()),
        row.Violations.ToString(CultureInfo.InvariantCulture),
        row.NeedsReview.ToString(CultureInfo.InvariantCulture),
        JsonNamingPolicy.CamelCase.ConvertName(row.Manual.ToString()),
        JsonNamingPolicy.CamelCase.ConvertName(row.Own.ToString()),
        row.PagesChecked.ToString(CultureInfo.InvariantCulture),
        row.PagesFailed.ToString(CultureInfo.InvariantCulture),
        samplePages.ToString(CultureInfo.InvariantCulture),
        JsonNamingPolicy.CamelCase.ConvertName(row.Status.ToString()),
        row.Note ?? string.Empty,
        row.Evidence.Count.ToString(CultureInfo.InvariantCulture),
        string.Join("\n", row.Evidence.Select(e =>
            $"{JsonNamingPolicy.CamelCase.ConvertName(e.Kind.ToString())}: {e.Value}" +
            (e.PageUrl is null ? string.Empty : $" ({e.PageUrl})") +
            (string.IsNullOrWhiteSpace(e.Note) ? string.Empty : $" – {e.Note}"))),
        row.Clause ?? string.Empty,
        row.Wcag is null ? row.Step ?? string.Empty : string.Empty,
        row.Wcag is null ? string.Empty : row.Step ?? string.Empty,
        row.Wcag is null ? string.Empty : string.Join(" ", row.Wcag),
    ];
}

/// <summary>The JSON download of an audit's table.</summary>
/// <param name="Format">Names the kind of file: <c>eqlio-audit-results</c>.</param>
/// <param name="Version">Raised when a field is removed or changes meaning.</param>
public record AuditTableExport(string Format, int Version, DateTimeOffset ExportedAt, string Language, AuditTable Audit)
{
    public const string FormatName = "eqlio-audit-results";
    public const int CurrentVersion = 1;
}

/// <param name="Lang">
/// <c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>; the project's report language when left out. A review report is in
/// Turkish, the report of an audit under the RGAA in French.
/// </param>
/// <param name="Kind">
/// <c>results</c> (the default), <c>review</c>, the review report of an audit against the Turkish checklist, or
/// <c>statement</c>, the files of an accessibility statement.
/// </param>
/// <param name="StatementId">For <c>statement</c>: which statement of the audit.</param>
/// <param name="ConformanceReportId">For <c>conformance</c>: which conformance report of the audit.</param>
/// <param name="NameTesters">
/// For <c>results</c>: name the testers of the assistive technology and user test sessions as entered. Left out or
/// false, the report numbers them ("Tester 1") and leaves the names out.
/// </param>
public record CreateAuditReportRequest(
    string? Lang, AuditReportKind? Kind = null, Guid? StatementId = null, bool NameTesters = false, Guid? ConformanceReportId = null);

/// <param name="DefaultLanguage">The project's report language, suggested for a new report; French for an audit under the RGAA.</param>
public record AuditReportList(string DefaultLanguage, IReadOnlyList<AuditReportDto> Items);

/// <param name="Status"><c>pending</c>, <c>running</c>, <c>ready</c> or <c>failed</c>.</param>
/// <param name="Kind"><c>results</c>, <c>review</c>, <c>statement</c> or <c>conformance</c>.</param>
/// <param name="StatementId">For a statement's files, the statement.</param>
/// <param name="ConformanceReportId">For a conformance report's files, the conformance report.</param>
public record AuditReportDto(
    Guid Id,
    Guid AuditId,
    AuditReportKind Kind,
    Guid? StatementId,
    string Language,
    ScanReportStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    long? HtmlBytes,
    long? PdfBytes,
    bool NameTesters = false,
    Guid? ConformanceReportId = null)
{
    public static AuditReportDto From(AuditReport report) => new(
        report.Id, report.AuditId, report.Kind, report.StatementId, report.Language, report.Status, report.CreatedAt, report.FinishedAt, report.HtmlBytes,
        report.PdfBytes, report.NameTesters, report.ConformanceReportId);
}
