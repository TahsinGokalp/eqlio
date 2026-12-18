using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Conformance;

/// <summary>What a report is drafted from: the completed audit's details.</summary>
/// <param name="SamplePages">How many pages the audit's sample has.</param>
public record ConformanceAudit(
    Guid AuditId,
    string AuditName,
    DateOnly Date,
    string? Auditor,
    AuditStandard Standard,
    string? StandardVersion,
    string WcagVersion,
    string WcagLevel,
    DateTimeOffset? LockedAt,
    string ProjectName,
    string SiteUrl,
    int SamplePages,
    AuditTableSummary Summary);

/// <summary>A criterion of the report with what the audit found and what a person chose.</summary>
/// <param name="AuditStatus">The criterion's status in the audit; null when the audit does not cover it.</param>
/// <param name="AuditNote">The note of the audit's result for the whole criterion.</param>
/// <param name="Suggested">The level the audit points to (<see cref="ConformanceRules.Suggest"/>); null without an audit result.</param>
/// <param name="Level">The level a person chose; null while none is chosen.</param>
public record ConformanceRow(
    string Number,
    string Name,
    string? NameLanguage,
    string? WcagLevel,
    string? WcagVersion,
    CriterionStatus? AuditStatus,
    string? AuditNote,
    int PagesFailed,
    int PagesChecked,
    ConformanceLevel? Suggested,
    ConformanceLevel? Level,
    string? Remarks);

/// <param name="NotApplicable">The whole chapter is left out as not applicable to the product.</param>
public record ConformanceChapterView(
    string Id,
    ConformanceStandard Standard,
    bool SeeWcag,
    bool UsuallyNotApplicable,
    bool NotApplicable,
    string? Notes,
    IReadOnlyList<ConformanceRow> Rows);

/// <summary>A report with what it is drafted from and what it still needs.</summary>
/// <param name="Missing">Mandatory content still to be given, by field name; files are built only when it is empty.</param>
/// <param name="Undecided">How many criteria have no level yet.</param>
/// <param name="NotEvaluated">How many criteria are marked not evaluated; while any is, the report is not complete.</param>
public record ConformanceView(
    Guid Id,
    Guid AuditId,
    ConformanceEdition Edition,
    string Language,
    ConformanceContent Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    ConformanceAudit Audit,
    IReadOnlyList<ConformanceChapterView> Chapters,
    IReadOnlyList<string> Missing,
    int Undecided,
    int NotEvaluated)
{
    /// <summary>The report with its audit; null when either is not there, or the audit is not of the project.</summary>
    public static async Task<ConformanceView?> LoadAsync(
        EqlioDbContext db, Guid reportId, Guid? auditId, Guid? projectId, CancellationToken cancellationToken)
    {
        var report = await db.ConformanceReports.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reportId && (auditId == null || r.AuditId == auditId), cancellationToken);
        if (report is null)
        {
            return null;
        }

        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == report.AuditId, cancellationToken);
        if (audit is null || (projectId is not null && audit.ProjectId != projectId))
        {
            return null;
        }

        var table = await AuditTable.LoadAsync(db, audit.Id, null, report.Language, cancellationToken);
        return table is null ? null : From(report, table);
    }

    /// <summary>The criteria of the report's edition for this audit.</summary>
    public static IReadOnlyList<ConformanceChapter> ChaptersOf(ConformanceReport report, AuditTable table) =>
        ConformanceCatalog.Chapters(report.Edition, table.WcagVersion, table.WcagLevel, report.Language);

    public static ConformanceView From(ConformanceReport report, AuditTable table)
    {
        var chapters = ChaptersOf(report, table);
        var entries = report.Content.Entries.GroupBy(e => (e.Chapter, e.Number)).ToDictionary(g => g.Key, g => g.Last());
        var chapterEntries = report.Content.Chapters.GroupBy(c => c.Chapter).ToDictionary(g => g.Key, g => g.Last());
        var views = chapters.Select(chapter =>
        {
            var chapterEntry = chapterEntries.GetValueOrDefault(chapter.Id);
            return new ConformanceChapterView(
                chapter.Id,
                chapter.Standard,
                chapter.SeeWcag,
                chapter.UsuallyNotApplicable,
                chapterEntry?.NotApplicable ?? false,
                chapterEntry?.Notes,
                [
                    .. chapter.Criteria.Select(criterion =>
                    {
                        var row = ConformanceRules.AuditRow(table, chapter, criterion.Number);
                        var entry = entries.GetValueOrDefault((chapter.Id, criterion.Number));
                        return new ConformanceRow(
                            criterion.Number,
                            criterion.Name,
                            criterion.NameLanguage,
                            criterion.WcagLevel,
                            criterion.WcagVersion,
                            row?.Status,
                            row?.Note,
                            row?.PagesFailed ?? 0,
                            row?.PagesChecked ?? 0,
                            row is null ? null : ConformanceRules.Suggest(row, table.Pages.Count),
                            entry?.Level,
                            entry?.Remarks);
                    }),
                ]);
        }).ToList();

        return new ConformanceView(
            report.Id,
            report.AuditId,
            report.Edition,
            report.Language,
            report.Content,
            report.CreatedAt,
            report.UpdatedAt,
            new ConformanceAudit(
                table.AuditId,
                table.AuditName,
                table.Date,
                table.Auditor,
                table.Standard,
                table.StandardVersion,
                table.WcagVersion,
                table.WcagLevel,
                table.LockedAt,
                table.ProjectName,
                table.SiteUrl,
                table.Pages.Count,
                table.Summary),
            views,
            ConformanceRules.Missing(report.Content, chapters),
            ConformanceRules.Undecided(report.Content, chapters),
            ConformanceRules.NotEvaluated(report.Content, chapters));
    }
}
