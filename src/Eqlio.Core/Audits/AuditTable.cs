using Eqlio.Core.Data;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Audits;

/// <summary>What the rule engine says about a success criterion, next to a person's result.</summary>
public enum AutomatedStatus
{
    /// <summary>The scan found failures for the criterion.</summary>
    Violations,

    /// <summary>The rules that check the criterion found no failure. This is not a pass: the rules cover only part of it.</summary>
    Clean,

    /// <summary>No rule checks the criterion; only a person can.</summary>
    NotCovered,

    /// <summary>The project has no finished scan to compare with.</summary>
    NoScan,
}

/// <summary>A criterion's status in the audit, from a person's results only.</summary>
public enum CriterionStatus
{
    Passed,

    Failed,

    NotApplicable,

    /// <summary>No person has given it an overall result yet, whatever the scan found.</summary>
    NotEvaluated,
}

/// <summary>
/// How a criterion's status is told and summed up (see <c>docs/audits.md</c>). The status comes from a person's
/// results only: a criterion the scan found clean is not evaluated until a person gives it a result.
/// </summary>
public static class AuditStatusRules
{
    /// <summary>The status of a criterion from its overall result (<see cref="AuditOutcomes.Overall"/>).</summary>
    public static CriterionStatus Status(AuditOutcome overall) => overall switch
    {
        AuditOutcome.Pass => CriterionStatus.Passed,
        AuditOutcome.Fail => CriterionStatus.Failed,
        AuditOutcome.NotApplicable => CriterionStatus.NotApplicable,
        _ => CriterionStatus.NotEvaluated,
    };

    /// <summary>What the scan says about a criterion.</summary>
    /// <param name="hasScan">Whether there is a scan to compare with.</param>
    public static AutomatedStatus Automated(WcagAutomation automation, int violations, bool hasScan) =>
        !hasScan ? AutomatedStatus.NoScan
        : violations > 0 ? AutomatedStatus.Violations
        : automation == WcagAutomation.Manual ? AutomatedStatus.NotCovered
        : AutomatedStatus.Clean;

    /// <summary>
    /// The counts of each status. The share of criteria met (passed or not applicable) is given only once every
    /// criterion is evaluated; until then it would read as more than the audit has shown.
    /// </summary>
    public static AuditTableSummary Summarize(IReadOnlyCollection<CriterionStatus> statuses)
    {
        var passed = statuses.Count(s => s == CriterionStatus.Passed);
        var failed = statuses.Count(s => s == CriterionStatus.Failed);
        var notApplicable = statuses.Count(s => s == CriterionStatus.NotApplicable);
        var notEvaluated = statuses.Count(s => s == CriterionStatus.NotEvaluated);
        int? metPercent = statuses.Count > 0 && notEvaluated == 0
            ? (int)Math.Floor(100.0 * (passed + notApplicable) / statuses.Count)
            : null;
        return new AuditTableSummary(statuses.Count, passed, failed, notApplicable, notEvaluated, metPercent);
    }
}

/// <param name="MetPercent">
/// The share of criteria passed or not applicable, rounded down; null while any criterion is not evaluated.
/// </param>
public record AuditTableSummary(int Total, int Passed, int Failed, int NotApplicable, int NotEvaluated, int? MetPercent);

/// <param name="FilePath">For a screenshot, its address in the API, relative to the installation.</param>
public record AuditTableEvidence(long Id, AuditEvidenceKind Kind, string? PageUrl, string Value, string? Note, string? FilePath);

/// <param name="Automated">What the scan says.</param>
/// <param name="Violations">Issues the scan found failing for the criterion.</param>
/// <param name="NeedsReview">Results the scan could not decide on and no one has decided yet.</param>
/// <param name="Manual">The overall result from a person's results.</param>
/// <param name="Own">The result given for the whole criterion.</param>
/// <param name="Note">The note of the result for the whole criterion.</param>
/// <param name="Status">The criterion's status in the audit, from <paramref name="Manual"/> only.</param>
/// <param name="Clause">
/// For an audit against EN 301 549, the clause the row stands for; a row of a clause checked by hand has the clause as
/// its number and no level.
/// </param>
/// <param name="Step">For an audit under BITV 2.0, the test step the row stands for, such as <c>9.1.1.1a</c>.</param>
/// <param name="CheckedBy">The e-mail addresses of everyone who recorded a result or test step of it.</param>
/// <param name="ReviewedBy">Who confirmed its results as the second person, when someone did.</param>
public record AuditTableRow(
    string Number,
    string Name,
    string Level,
    string Version,
    WcagAutomation Automation,
    string? UnderstandingUrl,
    AutomatedStatus Automated,
    int Violations,
    int NeedsReview,
    AuditOutcome Manual,
    AuditOutcome Own,
    string? Note,
    int PagesChecked,
    int PagesFailed,
    CriterionStatus Status,
    IReadOnlyList<AuditTableEvidence> Evidence,
    string? Clause = null,
    string? Step = null,
    IReadOnlyList<string>? CheckedBy = null,
    string? ReviewedBy = null,
    IReadOnlyList<string>? Wcag = null,
    IReadOnlyList<AuditOutcome>? PageOutcomes = null);

public record AuditTablePage(string Url, string? Title, SamplePageType PageType);

/// <summary>Every success criterion of an audit with the scan's finding, a person's result and the evidence.</summary>
/// <param name="ScanId">The scan the automated results come from; empty when there is none.</param>
/// <param name="Standard">What the audit is checked against.</param>
/// <param name="StandardVersion">For EN 301 549 and BITV 2.0, the version of EN 301 549; for the RGAA, its version; null for WCAG.</param>
/// <param name="Round">1 for a first audit, one more for each retest round.</param>
/// <param name="Findings">The findings recorded in the workspace.</param>
/// <param name="Comparison">For a retest round, how it compares with the round before.</param>
public record AuditTable(
    Guid AuditId,
    Guid ProjectId,
    string ProjectName,
    string SiteUrl,
    string AuditName,
    DateOnly Date,
    string? Auditor,
    AuditStatus AuditStatus,
    string WcagVersion,
    string WcagLevel,
    DateTimeOffset? LockedAt,
    Guid? ScanId,
    DateTimeOffset? ScanCreatedAt,
    IReadOnlyList<AuditTablePage> Pages,
    AuditTableSummary Summary,
    IReadOnlyList<AuditTableRow> Criteria,
    Turkey.AuditStandard Standard = Turkey.AuditStandard.Wcag,
    string? StandardVersion = null,
    int Round = 1,
    IReadOnlyList<AuditTableFinding>? Findings = null,
    AuditRoundComparison? Comparison = null,
    France.RgaaRates? Rgaa = null)
{
    /// <summary>The table of an audit, with criterion names in <paramref name="language"/>; null when the audit is not there.</summary>
    public static async Task<AuditTable?> LoadAsync(
        EqlioDbContext db, Guid auditId, Guid? projectId, string language, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking()
            .Where(a => a.Id == auditId && (projectId == null || a.ProjectId == projectId))
            .FirstOrDefaultAsync(cancellationToken);
        if (audit is null)
        {
            return null;
        }

        var project = await db.Projects.AsNoTracking()
            .Where(p => p.Id == audit.ProjectId)
            .Select(p => new { p.Name, p.BaseUrl })
            .FirstAsync(cancellationToken);
        var results = await AuditResults.LoadAsync(db, audit.Id, null, cancellationToken);
        var automated = await AutomatedFindings.LoadAsync(db, audit, cancellationToken);
        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == audit.Id)
            .OrderBy(p => p.Position)
            .Select(p => new AuditTablePage(p.Url, p.Title, p.PageType))
            .ToListAsync(cancellationToken);
        var evidence = (await db.AuditEvidence.AsNoTracking()
                .Where(e => e.AuditId == audit.Id)
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.Id)
                .ToListAsync(cancellationToken))
            // Evidence of a page no longer in the sample does not count, like that page's results.
            .Where(e => e.PageUrl is null || results.Pages.Contains(e.PageUrl))
            .ToLookup(e => e.Criterion);
        var checkedBy = await AuditRounds.CheckedByAsync(db, audit.Id, cancellationToken);
        var reviews = await db.AuditCriterionReviews.AsNoTracking()
            .Where(r => r.AuditId == audit.Id)
            .Select(r => new { r.Criterion, Email = db.Users.Where(u => u.Id == r.ReviewedBy).Select(u => u.Email).FirstOrDefault() })
            .ToDictionaryAsync(r => r.Criterion, r => r.Email, cancellationToken);

        var rgaa = audit.Standard == Turkey.AuditStandard.Rgaa;
        var rows = AuditCriteria.For(audit)
            .Select(c =>
            {
                var counts = automated.For(AuditCriteria.Wcag(audit, c.Number));
                var manual = results.Overall(c.Number);
                var own = results.Own(c.Number);
                var pageOutcomes = results.Pages.Select(url => results.OnPage(c.Number, url)?.Outcome ?? AuditOutcome.NotChecked).ToList();
                return new AuditTableRow(
                    c.Number,
                    c.Name(language),
                    c.Level,
                    c.Version,
                    c.Automation,
                    c.UnderstandingUrl,
                    AuditStatusRules.Automated(c.Automation, counts.Violations, automated.ScanId is not null),
                    counts.Violations,
                    counts.NeedsReview,
                    manual,
                    own?.Outcome ?? AuditOutcome.NotChecked,
                    own?.Note,
                    pageOutcomes.Count(o => o != AuditOutcome.NotChecked),
                    pageOutcomes.Count(o => o == AuditOutcome.Fail),
                    AuditStatusRules.Status(manual),
                    [
                        .. evidence[c.Number].Select(e => new AuditTableEvidence(
                            e.Id,
                            e.Kind,
                            e.PageUrl,
                            e.Value,
                            e.Note,
                            e.Kind == AuditEvidenceKind.Screenshot
                                ? $"/api/projects/{audit.ProjectId}/audits/{audit.Id}/evidence/{e.Id}/file"
                                : null)),
                    ],
                    AuditCriteria.Clause(audit, c.Number),
                    AuditCriteria.Step(audit, c.Number),
                    [.. checkedBy[c.Number]],
                    reviews.GetValueOrDefault(c.Number),
                    rgaa ? AuditCriteria.RgaaWcag(audit, c.Number) : null,
                    rgaa ? pageOutcomes : null);
            })
            .ToList();

        return new AuditTable(
            audit.Id,
            audit.ProjectId,
            project.Name,
            project.BaseUrl,
            audit.Name,
            audit.Date,
            audit.Auditor,
            audit.Status,
            audit.WcagVersion,
            audit.WcagLevel,
            audit.LockedAt,
            automated.ScanId,
            automated.ScanDate,
            pages,
            AuditStatusRules.Summarize([.. rows.Select(r => r.Status)]),
            rows,
            audit.Standard,
            AuditCriteria.StandardVersion(audit),
            audit.Round,
            await AuditRounds.FindingsAsync(db, audit.Id, cancellationToken),
            await AuditRounds.CompareAsync(db, audit, cancellationToken),
            rgaa ? RgaaRates(rows, results) : null);
    }

    /// <summary>The RGAA rates of an audit under the RGAA, from its rows and results.</summary>
    private static France.RgaaRates RgaaRates(IReadOnlyList<AuditTableRow> rows, AuditResults results)
    {
        var keys = rows.Select(r => r.Number).ToList();
        var own = rows.ToDictionary(r => r.Number, r => r.Own, StringComparer.Ordinal);
        var pages = results.Pages
            .Select((url, index) => (url, (IReadOnlyDictionary<string, AuditOutcome>)rows.ToDictionary(
                r => r.Number, r => r.PageOutcomes![index], StringComparer.Ordinal)))
            .ToList();
        return France.RgaaRateCalculator.ForAudit(keys, own, pages);
    }
}
