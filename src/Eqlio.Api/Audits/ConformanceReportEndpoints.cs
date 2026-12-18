using System.Text;
using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Conformance;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>
/// Accessibility conformance reports drafted from a completed audit (see <c>docs/conformance-reports.md</c>). Their
/// HTML and PDF are queued as audit reports of kind <c>conformance</c>; the editable document and the OpenACR file are
/// written when they are downloaded.
/// </summary>
public static class ConformanceReportEndpoints
{
    public static void MapConformanceReportEndpoints(this RouteGroupBuilder api)
    {
        var reports = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}/conformance-reports").WithTags("Audits");
        reports.MapGet("", List)
            .WithSummary("The audit's accessibility conformance reports")
            .Produces<List<ConformanceReportSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapPost("", Create)
            .WithSummary("Draft an accessibility conformance report from the completed audit")
            .Produces<ConformanceView>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        reports.MapGet("/{reportId:guid}", Show)
            .WithSummary("A conformance report with the audit's suggestions and what it still needs")
            .Produces<ConformanceView>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapPut("/{reportId:guid}", Update)
            .WithSummary("Replace what a conformance report says")
            .Produces<ConformanceView>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapDelete("/{reportId:guid}", Delete)
            .WithSummary("Remove a conformance report with its files")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        reports.MapGet("/{reportId:guid}/openacr", (Guid id, Guid auditId, Guid reportId, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken) =>
                DownloadAsync(id, auditId, reportId, db, time, openAcr: true, cancellationToken))
            .WithSummary("The report as an OpenACR file (YAML)")
            .Produces<string>(StatusCodes.Status200OK, "application/yaml")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        reports.MapGet("/{reportId:guid}/document", (Guid id, Guid auditId, Guid reportId, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken) =>
                DownloadAsync(id, auditId, reportId, db, time, openAcr: false, cancellationToken))
            .WithSummary("The report as an editable word-processing document (.docx)")
            .Produces<byte[]>(StatusCodes.Status200OK, ConformanceDocx.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> List(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var table = await AuditTable.LoadAsync(db, auditId, id, "en", cancellationToken);
        if (table is null)
        {
            return Results.NotFound();
        }

        var reports = await db.ConformanceReports.AsNoTracking()
            .Where(r => r.AuditId == auditId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
        return Results.Ok(reports.Select(r =>
        {
            var view = ConformanceView.From(r, table);
            return new ConformanceReportSummary(
                r.Id, r.Edition, r.Language, r.Content.ProductName, view.Missing.Count, view.Undecided, view.NotEvaluated, r.CreatedAt, r.UpdatedAt);
        }).ToList());
    }

    private static async Task<IResult> Create(
        Guid id,
        Guid auditId,
        CreateConformanceReportRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        if (request.Edition is not { } edition || !Enum.IsDefined(edition))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["edition"] = ["Choose wcag, section508, eu or international."],
            });
        }

        var language = request.Language ?? ConformanceCatalog.Languages[0];
        if (!ConformanceCatalog.Languages.Contains(language))
        {
            errors["language"] = [$"A conformance report is written in: {string.Join(", ", ConformanceCatalog.Languages)}."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!ConformanceRules.Supports(audit.Standard))
        {
            return Results.Problem(
                title: "A conformance report is drafted from an audit against WCAG or EN 301 549.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "unsupportedStandard" });
        }

        // A report declares what an evaluation found; the audit's results must be final first.
        if (!audit.Locked)
        {
            return Results.Problem(
                title: "Complete and lock the audit before drafting a conformance report from it.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "notCompleted" });
        }

        if (await db.ConformanceReports.CountAsync(r => r.AuditId == audit.Id, cancellationToken) >= ConformanceReport.MaxPerAudit)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["edition"] = [$"An audit can have at most {ConformanceReport.MaxPerAudit} conformance reports."],
            });
        }

        var table = (await AuditTable.LoadAsync(db, audit.Id, null, language, cancellationToken))!;
        var now = time.GetUtcNow();
        var report = new ConformanceReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = audit.Id,
            Edition = edition,
            Language = language,
            Content = ConformanceRules.Draft(table, audit, DateOnly.FromDateTime(now.UtcDateTime)),
            CreatedAt = now,
            UpdatedAt = now,
            UpdatedBy = UserId(context, users),
        };
        db.ConformanceReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{id}/audits/{audit.Id}/conformance-reports/{report.Id}", ConformanceView.From(report, table));
    }

    private static async Task<IResult> Show(Guid id, Guid auditId, Guid reportId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await ConformanceView.LoadAsync(db, reportId, auditId, id, cancellationToken) is { } view ? Results.Ok(view) : Results.NotFound();

    private static async Task<IResult> Update(
        Guid id,
        Guid auditId,
        Guid reportId,
        UpdateConformanceReportRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        var report = audit is null
            ? null
            : await db.ConformanceReports.FirstOrDefaultAsync(r => r.Id == reportId && r.AuditId == audit.Id, cancellationToken);
        if (report is null)
        {
            return Results.NotFound();
        }

        var table = (await AuditTable.LoadAsync(db, audit!.Id, null, report.Language, cancellationToken))!;
        if (!ConformanceRules.TryValidate(request.Content, ConformanceView.ChaptersOf(report, table), out var content, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        report.Content = content;
        report.UpdatedAt = time.GetUtcNow();
        report.UpdatedBy = UserId(context, users);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ConformanceView.From(report, table));
    }

    private static async Task<IResult> Delete(
        Guid id, Guid auditId, Guid reportId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var found = await db.ConformanceReports
            .AnyAsync(r => r.Id == reportId && r.AuditId == auditId && db.Audits.Any(a => a.Id == auditId && a.ProjectId == id), cancellationToken);
        if (!found)
        {
            return Results.NotFound();
        }

        var files = await db.AuditReports.AsNoTracking()
            .Where(r => r.ConformanceReportId == reportId)
            .Select(r => new { r.HtmlPath, r.PdfPath })
            .ToListAsync(cancellationToken);
        await db.ConformanceReports.Where(r => r.Id == reportId).ExecuteDeleteAsync(cancellationToken);
        foreach (var file in files)
        {
            evidence.Delete(file.HtmlPath);
            evidence.Delete(file.PdfPath);
        }

        return Results.NoContent();
    }

    /// <summary>The OpenACR file or the editable document, written now from the report as saved.</summary>
    private static async Task<IResult> DownloadAsync(
        Guid id, Guid auditId, Guid reportId, EqlioDbContext db, TimeProvider time, bool openAcr, CancellationToken cancellationToken)
    {
        var view = await ConformanceView.LoadAsync(db, reportId, auditId, id, cancellationToken);
        if (view is null)
        {
            return Results.NotFound();
        }

        if (view.Missing.Count > 0)
        {
            return Results.Problem(
                title: "The conformance report still lacks mandatory content.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "incomplete", ["missing"] = view.Missing, ["undecided"] = view.Undecided });
        }

        var host = Uri.TryCreate(view.Audit.SiteUrl, UriKind.Absolute, out var uri) ? uri.Host : "site";
        var name = $"eqlio-conformance-report-{host}-{view.Audit.Date:yyyy-MM-dd}-{view.Language}";
        var file = openAcr
            ? Results.File(Encoding.UTF8.GetBytes(OpenAcrWriter.Write(view)), OpenAcrWriter.ContentType, name + ".yaml")
            : Results.File(ConformanceDocx.Write(view, time.GetUtcNow()), ConformanceDocx.ContentType, name + ".docx");
        return new Download(file);
    }

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;

    /// <summary>A download that may not be cached or shown inside the panel.</summary>
    private sealed class Download(IResult inner) : IResult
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

/// <param name="Edition"><c>wcag</c>, <c>section508</c>, <c>eu</c> or <c>international</c>.</param>
/// <param name="Language"><c>en</c> (the default), <c>tr</c> or <c>de</c>.</param>
public record CreateConformanceReportRequest(ConformanceEdition? Edition, string? Language);

/// <param name="Content">Everything the report says; it replaces what was there.</param>
public record UpdateConformanceReportRequest(ConformanceContent? Content);

/// <param name="Missing">How many mandatory items are still missing.</param>
/// <param name="Undecided">How many criteria have no level yet.</param>
/// <param name="NotEvaluated">How many criteria are marked not evaluated; while any is, the report is not complete.</param>
public record ConformanceReportSummary(
    Guid Id,
    ConformanceEdition Edition,
    string Language,
    string? ProductName,
    int Missing,
    int Undecided,
    int NotEvaluated,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
