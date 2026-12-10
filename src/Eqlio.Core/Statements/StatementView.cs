using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Statements;

/// <summary>What a statement is drafted from: the completed audit's details and the count of its criteria by status.</summary>
/// <param name="SamplePages">How many pages the audit's sample has.</param>
/// <param name="PageUrls">The addresses of the sample's pages, in order.</param>
/// <param name="Rgaa">For an audit under the RGAA, its rates.</param>
public record StatementAudit(
    Guid AuditId,
    string AuditName,
    DateOnly Date,
    string? Auditor,
    string WcagVersion,
    string WcagLevel,
    AuditPlatform Platform,
    DateTimeOffset? LockedAt,
    string ProjectName,
    string SiteUrl,
    int SamplePages,
    AuditTableSummary Summary,
    IReadOnlyList<string>? PageUrls = null,
    Audits.France.RgaaRates? Rgaa = null,
    string? StandardVersion = null);

/// <summary>A failed criterion of the audit, which the statement can list as not accessible.</summary>
public record StatementCriterion(string Number, string Name, string? Note);

/// <summary>A statement with what it is drafted from and what it still needs.</summary>
/// <param name="Suggested">The status the audit's results point to (<see cref="StatementRules.Suggest"/>).</param>
/// <param name="FullNeedsConfirmation">Whether full compliance can be declared only with a person's explicit confirmation.</param>
/// <param name="Missing">Mandatory content still to be given, by field name; files are built only when it is empty.</param>
public record StatementView(
    Guid Id,
    Guid AuditId,
    StatementTemplate Template,
    string Language,
    StatementContent Content,
    DateTimeOffset? FullConfirmedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    StatementAudit Audit,
    ComplianceStatus? Suggested,
    bool FullNeedsConfirmation,
    IReadOnlyList<StatementCriterion> Failed,
    IReadOnlyList<string> Missing)
{
    /// <summary>The statement with its audit; null when either is not there, or the audit is not of the project.</summary>
    public static async Task<StatementView?> LoadAsync(
        EqlioDbContext db, Guid statementId, Guid? auditId, Guid? projectId, CancellationToken cancellationToken)
    {
        var statement = await db.AccessibilityStatements.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == statementId && (auditId == null || s.AuditId == auditId), cancellationToken);
        if (statement is null)
        {
            return null;
        }

        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == statement.AuditId, cancellationToken);
        if (audit is null || (projectId is not null && audit.ProjectId != projectId))
        {
            return null;
        }

        var table = await AuditTable.LoadAsync(db, audit.Id, null, statement.Language, cancellationToken);
        return table is null ? null : From(statement, audit, table);
    }

    public static StatementView From(AccessibilityStatement statement, Audit audit, AuditTable table) => new(
        statement.Id,
        statement.AuditId,
        statement.Template,
        statement.Language,
        statement.Content,
        statement.FullConfirmedAt,
        statement.CreatedAt,
        statement.UpdatedAt,
        new StatementAudit(
            audit.Id,
            audit.Name,
            audit.Date,
            audit.Auditor,
            audit.WcagVersion,
            audit.WcagLevel,
            audit.Platform,
            audit.LockedAt,
            table.ProjectName,
            table.SiteUrl,
            table.Pages.Count,
            table.Summary,
            [.. table.Pages.Select(p => p.Url)],
            table.Rgaa,
            table.StandardVersion),
        statement.Template == StatementTemplate.France
            ? table.Rgaa is { } rates ? StatementRules.SuggestRgaa(rates) : ComplianceStatus.NotCompliant
            : StatementRules.HasStatus(statement.Template, statement.Content.Basis) ? StatementRules.Suggest(table.Summary) : null,
        statement.Template == StatementTemplate.France
            ? table.Rgaa is not { Complete: true, NonConforming: 0 }
            : StatementRules.FullNeedsConfirmation(table.Summary),
        [.. table.Criteria.Where(c => c.Status == CriterionStatus.Failed).Select(c => new StatementCriterion(c.Number, c.Name, c.Note))],
        StatementRules.Missing(statement.Template, statement.Content));
}
