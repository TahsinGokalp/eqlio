using Eqlio.Core.Audits.Europe;
using Eqlio.Core.Audits.France;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits;

/// <summary>
/// The items an audit's checklist holds, in the order its standard lists them: the WCAG success criteria of its version
/// and level, for EN 301 549 the clauses of its version (the WCAG criteria of chapter 9 and the clauses checked by hand,
/// numbered with the clause), for BITV 2.0 the test steps of its EN 301 549 version (<see cref="BitvSteps"/>), or for
/// the RGAA its criteria (<see cref="Rgaa"/>, numbered <c>RGAA-1.1</c>).
/// </summary>
public static class AuditCriteria
{
    public static IReadOnlyList<WcagCriterion> For(Audit audit) =>
        audit.Standard == AuditStandard.Rgaa ? Rgaa.Items
        : Version(audit) is { } version
            ? audit.Standard == AuditStandard.Bitv ? BitvSteps.Items(version) : En301549.Items(version)
            : [.. WcagCatalog.For(audit.WcagVersion, audit.WcagLevel)];

    /// <summary>The item with this number if the audit's standard includes it.</summary>
    public static WcagCriterion? Find(Audit audit, string number) =>
        audit.Standard == AuditStandard.Rgaa || Version(audit) is not null
            ? For(audit).FirstOrDefault(c => c.Number == number)
            : WcagCatalog.Find(number) is { } criterion && criterion.AppliesTo(audit.WcagVersion, audit.WcagLevel) ? criterion : null;

    /// <summary>
    /// The EN 301 549 clause an item stands for in an audit against that standard or under BITV 2.0: <c>9.1.4.3</c> for
    /// 1.4.3, <c>9.1.1.1</c> for the test step 9.1.1.1a, or the item's own number for a clause checked by hand; null for
    /// other standards and for the checks BITV 2.0 adds.
    /// </summary>
    public static string? Clause(Audit audit, string number) =>
        Version(audit) is { } version
            ? audit.Standard == AuditStandard.Bitv
                ? BitvSteps.Find(version, number)?.Clause
                : version.ClauseForCriterion(number)?.Number ?? version.Clause(number)?.Number
            : null;

    /// <summary>
    /// For an audit under BITV 2.0, the test step an item stands for (<c>9.1.4.3</c>, <c>9.1.1.1a</c>, <c>BITV-4.1</c>);
    /// under the RGAA, the criterion's number (<c>1.1</c> for <c>RGAA-1.1</c>); null otherwise.
    /// </summary>
    public static string? Step(Audit audit, string number) =>
        audit.Standard == AuditStandard.Rgaa ? Rgaa.Find(number)?.Number
        : audit.Standard == AuditStandard.Bitv && Version(audit) is { } version ? BitvSteps.Find(version, number)?.Step : null;

    /// <summary>For an audit under the RGAA, the WCAG success criteria an item maps to; empty otherwise.</summary>
    public static IReadOnlyList<string> RgaaWcag(Audit audit, string number) =>
        audit.Standard == AuditStandard.Rgaa && Rgaa.Find(number) is { } criterion ? criterion.Wcag : [];

    /// <summary>
    /// The WCAG success criterion an item checks, for what the scan found and for issues recorded from it: the item
    /// itself for a criterion, the whole criterion for a test step that is part of one (1.1.1 for 9.1.1.1a), and the
    /// item's own number for an item without a WCAG counterpart or with several (an RGAA criterion: what the scan found
    /// for it comes from the rules tagged with its tests).
    /// </summary>
    public static string Wcag(Audit audit, string number) =>
        audit.Standard == AuditStandard.Bitv && Version(audit) is { } version && BitvSteps.Find(version, number) is { Wcag: { } wcag }
            ? wcag
            : number;

    /// <summary>The version of the audit's standard: of EN 301 549 (also under BITV 2.0) or of the RGAA; null for WCAG.</summary>
    public static string? StandardVersion(Audit audit) =>
        audit.Standard == AuditStandard.Rgaa ? audit.ChecklistVersion ?? Rgaa.Version : Version(audit)?.Version;

    /// <summary>The EN 301 549 version of an audit against that standard or under BITV 2.0.</summary>
    public static En301549Version? Version(Audit audit) =>
        audit.Standard is AuditStandard.En301549 or AuditStandard.Bitv ? En301549.Find(audit.ChecklistVersion) ?? En301549.Default : null;
}
