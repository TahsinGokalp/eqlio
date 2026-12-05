using Eqlio.Core.Audits.Europe;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits;

/// <summary>
/// The items an audit's checklist holds, in the order its standard lists them: the WCAG success criteria of its version
/// and level, or for EN 301 549 the clauses of its version (the WCAG criteria of chapter 9 and the clauses checked by
/// hand, numbered with the clause).
/// </summary>
public static class AuditCriteria
{
    public static IReadOnlyList<WcagCriterion> For(Audit audit) =>
        Version(audit) is { } version
            ? En301549.Items(version)
            : [.. WcagCatalog.For(audit.WcagVersion, audit.WcagLevel)];

    /// <summary>The item with this number if the audit's standard includes it.</summary>
    public static WcagCriterion? Find(Audit audit, string number) =>
        Version(audit) is { } version
            ? En301549.Items(version).FirstOrDefault(c => c.Number == number)
            : WcagCatalog.Find(number) is { } criterion && criterion.AppliesTo(audit.WcagVersion, audit.WcagLevel) ? criterion : null;

    /// <summary>
    /// The EN 301 549 clause an item stands for in an audit against that standard: <c>9.1.4.3</c> for 1.4.3, or the
    /// item's own number for a clause checked by hand; null for other standards.
    /// </summary>
    public static string? Clause(Audit audit, string number) =>
        Version(audit) is { } version
            ? version.ClauseForCriterion(number)?.Number ?? version.Clause(number)?.Number
            : null;

    /// <summary>The EN 301 549 version of an audit against that standard.</summary>
    public static En301549Version? Version(Audit audit) =>
        audit.Standard == AuditStandard.En301549 ? En301549.Find(audit.ChecklistVersion) ?? En301549.Default : null;
}
