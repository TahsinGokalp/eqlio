using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Eqlio.Core.Statements;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>
/// Accessibility statements drafted from a completed audit (see <c>docs/statements.md</c>). Their files are queued as
/// audit reports of kind <c>statement</c>.
/// </summary>
public static class StatementEndpoints
{
    public static void MapStatementEndpoints(this RouteGroupBuilder api)
    {
        var statements = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}/statements").WithTags("Audits");
        statements.MapGet("", List)
            .WithSummary("The audit's accessibility statements")
            .Produces<List<StatementSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        statements.MapPost("", Create)
            .WithSummary("Draft an accessibility statement from the completed audit")
            .Produces<StatementView>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        statements.MapGet("/{statementId:guid}", Show)
            .WithSummary("A statement with what it is drafted from and what it still needs")
            .Produces<StatementView>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        statements.MapPut("/{statementId:guid}", Update)
            .WithSummary("Replace what a statement says; declaring full compliance may need an explicit confirmation")
            .Produces<StatementView>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        statements.MapDelete("/{statementId:guid}", Delete)
            .WithSummary("Remove a statement with its files")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Audits.AnyAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var statements = await db.AccessibilityStatements.AsNoTracking()
            .Where(s => s.AuditId == auditId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
        return Results.Ok(statements.Select(s => new StatementSummary(
            s.Id, s.Template, s.Language, s.Content.Basis, s.Content.Status, StatementRules.Missing(s.Template, s.Content).Count, s.CreatedAt, s.UpdatedAt)).ToList());
    }

    private static async Task<IResult> Create(
        Guid id,
        Guid auditId,
        CreateStatementRequest request,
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
        if (request.Template is not { } template || !Enum.IsDefined(template))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["template"] = ["Choose eu, germany, unitedKingdom or france."] });
        }

        var languages = StatementRules.Languages(template);
        var language = request.Language ?? languages[0];
        if (!languages.Contains(language))
        {
            errors["language"] = [$"This template is written in: {string.Join(", ", languages)}."];
        }

        if (request.Basis is { } basis && (template != StatementTemplate.Germany || !Enum.IsDefined(basis)))
        {
            errors["basis"] = ["Only the German template has a basis: bitv or bfsg."];
        }

        if (!StatementRules.Fits(template, audit.Standard))
        {
            // The French statement reports the RGAA's rates, which only an audit under the RGAA has; such an audit has no
            // other statement.
            errors["template"] = [template == StatementTemplate.France
                ? "The French statement is drafted from an audit under the RGAA."
                : "An audit under the RGAA is declared with the French statement."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // A statement declares what an evaluation found; the audit's results must be final first.
        if (!audit.Locked)
        {
            return Results.Problem(
                title: "Complete and lock the audit before drafting a statement from it.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "notCompleted" });
        }

        if (await db.AccessibilityStatements.CountAsync(s => s.AuditId == audit.Id, cancellationToken) >= AccessibilityStatement.MaxPerAudit)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["template"] = [$"An audit can have at most {AccessibilityStatement.MaxPerAudit} statements."],
            });
        }

        var table = (await AuditTable.LoadAsync(db, audit.Id, null, language, cancellationToken))!;
        var now = time.GetUtcNow();
        var statement = new AccessibilityStatement
        {
            Id = Guid.CreateVersion7(),
            AuditId = audit.Id,
            Template = template,
            Language = language,
            Content = StatementRules.Draft(table, audit, template, language, request.Basis, DateOnly.FromDateTime(now.UtcDateTime)),
            CreatedAt = now,
            UpdatedAt = now,
            UpdatedBy = UserId(context, users),
        };
        db.AccessibilityStatements.Add(statement);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/projects/{id}/audits/{audit.Id}/statements/{statement.Id}",
            StatementView.From(statement, audit, table));
    }

    private static async Task<IResult> Show(Guid id, Guid auditId, Guid statementId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await StatementView.LoadAsync(db, statementId, auditId, id, cancellationToken) is { } view ? Results.Ok(view) : Results.NotFound();

    private static async Task<IResult> Update(
        Guid id,
        Guid auditId,
        Guid statementId,
        UpdateStatementRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        var statement = audit is null
            ? null
            : await db.AccessibilityStatements.FirstOrDefaultAsync(s => s.Id == statementId && s.AuditId == audit.Id, cancellationToken);
        if (statement is null)
        {
            return Results.NotFound();
        }

        var criteria = AuditCriteria.For(audit!).Select(c => c.Number).ToHashSet(StringComparer.Ordinal);
        if (!StatementRules.TryValidate(statement.Template, request.Content, criteria, out var content, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var table = (await AuditTable.LoadAsync(db, audit.Id, null, statement.Language, cancellationToken))!;
        var now = time.GetUtcNow();
        var user = UserId(context, users);
        if (content.Status == ComplianceStatus.Full)
        {
            // Full compliance is never declared by the audit alone. While criteria failed or are not evaluated, the
            // person declaring it confirms it explicitly, once.
            var needsConfirmation = statement.Template == StatementTemplate.France
                ? table.Rgaa is not { Complete: true, NonConforming: 0 }
                : StatementRules.FullNeedsConfirmation(table.Summary);
            if (needsConfirmation && statement.FullConfirmedAt is null)
            {
                if (request.ConfirmFullCompliance != true)
                {
                    return Results.Problem(
                        title: "The audit has criteria that failed or are not evaluated. Confirm explicitly to declare full compliance.",
                        statusCode: StatusCodes.Status409Conflict,
                        extensions: new Dictionary<string, object?>
                        {
                            ["code"] = "confirmationRequired",
                            ["failed"] = table.Summary.Failed,
                            ["notEvaluated"] = table.Summary.NotEvaluated,
                        });
                }

                statement.FullConfirmedAt = now;
                statement.FullConfirmedBy = user;
            }
        }
        else
        {
            statement.FullConfirmedAt = null;
            statement.FullConfirmedBy = null;
        }

        statement.Content = content;
        statement.UpdatedAt = now;
        statement.UpdatedBy = user;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(StatementView.From(statement, audit, table));
    }

    private static async Task<IResult> Delete(
        Guid id, Guid auditId, Guid statementId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var found = await db.AccessibilityStatements
            .AnyAsync(s => s.Id == statementId && s.AuditId == auditId && db.Audits.Any(a => a.Id == auditId && a.ProjectId == id), cancellationToken);
        if (!found)
        {
            return Results.NotFound();
        }

        var files = await db.AuditReports.AsNoTracking()
            .Where(r => r.StatementId == statementId)
            .Select(r => new { r.HtmlPath, r.PdfPath })
            .ToListAsync(cancellationToken);
        await db.AccessibilityStatements.Where(s => s.Id == statementId).ExecuteDeleteAsync(cancellationToken);
        foreach (var file in files)
        {
            evidence.Delete(file.HtmlPath);
            evidence.Delete(file.PdfPath);
        }

        return Results.NoContent();
    }

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;
}

/// <param name="Template">
/// <c>eu</c>, <c>germany</c>, <c>unitedKingdom</c> or <c>france</c>; <c>france</c> only, and only it, for an audit under
/// the RGAA.
/// </param>
/// <param name="Language">For the EU model <c>en</c>, <c>tr</c> or <c>de</c>; Germany is <c>de</c>, the United Kingdom <c>en</c>, France <c>fr</c>.</param>
/// <param name="Basis">For Germany: <c>bitv</c> (the default) or <c>bfsg</c>.</param>
public record CreateStatementRequest(StatementTemplate? Template, string? Language, GermanBasis? Basis);

/// <param name="Content">Everything the statement says; it replaces what was there.</param>
/// <param name="ConfirmFullCompliance">
/// Needed to declare full compliance while the audit has criteria failed or not evaluated.
/// </param>
public record UpdateStatementRequest(StatementContent? Content, bool? ConfirmFullCompliance);

/// <param name="Missing">How many mandatory items are still missing.</param>
public record StatementSummary(
    Guid Id,
    StatementTemplate Template,
    string Language,
    GermanBasis? Basis,
    ComplianceStatus? Status,
    int Missing,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
