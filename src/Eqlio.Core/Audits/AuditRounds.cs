using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Audits;

/// <summary>A finding as the results table, its downloads and the report show it.</summary>
/// <param name="Pages">The sample pages it is on; empty for the whole site.</param>
/// <param name="Retest">For a finding carried over from the previous round, whether it is fixed now.</param>
public record AuditTableFinding(
    long Id,
    string Criterion,
    string Title,
    string Severity,
    IReadOnlyList<string> AffectedUsers,
    string? StepsToReproduce,
    string? Recommendation,
    IReadOnlyList<string> Pages,
    FindingRetest? Retest);

/// <summary>A criterion whose status differs between the previous round and this one.</summary>
public record CriterionChange(string Number, CriterionStatus Before, CriterionStatus After);

/// <summary>How a retest round compares with the round before it.</summary>
/// <param name="CriteriaFixed">Criteria that failed before and passed or are not applicable now.</param>
/// <param name="CriteriaStillFailing">Criteria that failed in both rounds.</param>
/// <param name="CriteriaNewlyFailing">Criteria that fail now and did not before.</param>
/// <param name="Changes">Every criterion whose status changed, in the standard's order.</param>
public record AuditRoundComparison(
    Guid PreviousAuditId,
    string PreviousName,
    DateOnly PreviousDate,
    int PreviousRound,
    int Round,
    AuditTableSummary Before,
    AuditTableSummary After,
    int FindingsFixed,
    int FindingsPersisting,
    int FindingsPending,
    int CriteriaFixed,
    int CriteriaStillFailing,
    int CriteriaNewlyFailing,
    IReadOnlyList<CriterionChange> Changes);

/// <summary>Findings, retest rounds and how a round compares with the one before (see <c>docs/audit-workspace.md</c>).</summary>
public static class AuditRounds
{
    /// <summary>The status of each item of an audit's standard, from a person's results.</summary>
    public static async Task<IReadOnlyList<(string Number, CriterionStatus Status)>> StatusesAsync(
        EqlioDbContext db, Audit audit, CancellationToken cancellationToken)
    {
        var results = await AuditResults.LoadAsync(db, audit.Id, null, cancellationToken);
        return [.. AuditCriteria.For(audit).Select(c => (c.Number, AuditStatusRules.Status(results.Overall(c.Number))))];
    }

    public static async Task<IReadOnlyList<AuditTableFinding>> FindingsAsync(EqlioDbContext db, Guid auditId, CancellationToken cancellationToken) =>
        [
            .. (await db.AuditFindings.AsNoTracking()
                    .Where(f => f.AuditId == auditId)
                    .OrderBy(f => f.Id)
                    .ToListAsync(cancellationToken))
                .Select(f => new AuditTableFinding(
                    f.Id, f.Criterion, f.Title, f.Severity, f.AffectedUsers, f.StepsToReproduce, f.Recommendation, f.Pages, f.Retest)),
        ];

    /// <summary>The comparison of a retest round with the previous round; null for a first round or once that is deleted.</summary>
    public static async Task<AuditRoundComparison?> CompareAsync(EqlioDbContext db, Audit audit, CancellationToken cancellationToken)
    {
        if (audit.PreviousAuditId is not { } previousId ||
            await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == previousId, cancellationToken) is not { } previous)
        {
            return null;
        }

        var before = (await StatusesAsync(db, previous, cancellationToken)).ToDictionary(s => s.Number, s => s.Status);
        var after = await StatusesAsync(db, audit, cancellationToken);
        var changes = new List<CriterionChange>();
        int fixedCount = 0, stillFailing = 0, newlyFailing = 0;
        foreach (var (number, status) in after)
        {
            var was = before.GetValueOrDefault(number, CriterionStatus.NotEvaluated);
            if (was != status)
            {
                changes.Add(new CriterionChange(number, was, status));
            }

            if (was == CriterionStatus.Failed && status is CriterionStatus.Passed or CriterionStatus.NotApplicable)
            {
                fixedCount++;
            }
            else if (was == CriterionStatus.Failed && status == CriterionStatus.Failed)
            {
                stillFailing++;
            }
            else if (was != CriterionStatus.Failed && status == CriterionStatus.Failed)
            {
                newlyFailing++;
            }
        }

        var carried = await db.AuditFindings.AsNoTracking()
            .Where(f => f.AuditId == audit.Id && f.Retest != null)
            .GroupBy(f => f.Retest)
            .Select(g => new { Retest = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Retest!.Value, g => g.Count, cancellationToken);

        return new AuditRoundComparison(
            previous.Id,
            previous.Name,
            previous.Date,
            previous.Round,
            audit.Round,
            AuditStatusRules.Summarize([.. before.Values]),
            AuditStatusRules.Summarize([.. after.Select(s => s.Status)]),
            carried.GetValueOrDefault(FindingRetest.Fixed),
            carried.GetValueOrDefault(FindingRetest.Persists),
            carried.GetValueOrDefault(FindingRetest.Pending),
            fixedCount,
            stillFailing,
            newlyFailing,
            changes);
    }

    /// <summary>
    /// The e-mail addresses of everyone who recorded a result or a test step of the audit, by criterion, so the table
    /// and the report can say who checked what.
    /// </summary>
    public static async Task<ILookup<string, string>> CheckedByAsync(EqlioDbContext db, Guid auditId, CancellationToken cancellationToken)
    {
        var fromResults = db.AuditResultChanges.Where(c => c.AuditId == auditId && c.UserId != null)
            .Select(c => new { c.Criterion, UserId = c.UserId!.Value });
        var fromSteps = db.AuditStepResults.Where(r => r.AuditId == auditId && r.UpdatedBy != null)
            .Select(r => new { r.Criterion, UserId = r.UpdatedBy!.Value });
        var pairs = await fromResults.Union(fromSteps)
            .Join(db.Users.Where(u => u.Email != null), p => p.UserId, u => u.Id, (p, u) => new { p.Criterion, Email = u.Email! })
            .Distinct()
            .ToListAsync(cancellationToken);
        return pairs.OrderBy(p => p.Email, StringComparer.Ordinal).ToLookup(p => p.Criterion, p => p.Email);
    }
}
