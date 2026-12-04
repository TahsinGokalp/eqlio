using Eqlio.Core.Data;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Audits.Turkey;

/// <param name="Text">Eqlio's summary for the audit's platform; the official text is in the ministry's document.</param>
/// <param name="Answer">The answer as given, also when the question is skipped.</param>
/// <param name="Result">What the answer comes to; skipped questions are not counted.</param>
public record ReviewQuestion(
    int Number,
    ChecklistQuestionKind Kind,
    string Text,
    ChecklistBranch? Branch,
    bool Exception,
    ChecklistAnswer? Answer,
    QuestionResult Result,
    string? Note,
    string? Evidence,
    DateTimeOffset? UpdatedAt);

/// <param name="Number">The checklist's criterion number, 1 to 31.</param>
/// <param name="Wcag">The WCAG success criterion.</param>
/// <param name="Name">The WCAG criterion's name in Turkish.</param>
/// <param name="Violations">Issues the scan found failing for the WCAG criterion.</param>
/// <param name="NeedsReview">Results the scan could not decide on for it and no one has decided yet.</param>
public record ReviewCriterion(
    int Number,
    int Principle,
    string Wcag,
    string Name,
    string? UnderstandingUrl,
    ChecklistCriterionStatus Status,
    AutomatedStatus Automated,
    int Violations,
    int NeedsReview,
    IReadOnlyList<ReviewQuestion> Questions);

public record ReviewMember(long Id, string Name, string? Title, string? Unit, bool WebMobileUnit);

public record ReviewTest(
    long Id,
    ReviewStage Stage,
    DateOnly Date,
    string PerformedBy,
    DisabilityGroup? DisabilityGroup,
    string? AssistiveTechnology,
    string? Tools,
    string? Result);

/// <param name="Version">The checklist version the audit answers.</param>
/// <param name="Title">The checklist's title as published.</param>
public record ReviewSource(string Version, string Title, string Publisher, string SourceUrl, DateOnly DocumentDate, DateOnly AccessedOn);

/// <param name="CommissionWarnings"><c>tooFewMembers</c> (fewer than three) and <c>noWebMobileUnit</c>.</param>
/// <param name="MissingGroups">The required disability groups no user test was recorded for.</param>
/// <param name="MissingStages">The stages no test was recorded for.</param>
public record ReviewChecks(
    IReadOnlyList<string> CommissionWarnings,
    IReadOnlyList<DisabilityGroup> MissingGroups,
    IReadOnlyList<ReviewStage> MissingStages);

/// <summary>
/// Everything of an audit against the Turkish checklist: the questions with their answers and what they come to, the
/// scan's findings for each criterion, the commission and the tests of the three stages.
/// </summary>
public record TurkeyReview(
    Guid AuditId,
    Guid ProjectId,
    string ProjectName,
    string SiteUrl,
    string AuditName,
    DateOnly Date,
    string? Auditor,
    string? Institution,
    AuditPlatform Platform,
    AuditStatus AuditStatus,
    DateTimeOffset? LockedAt,
    Guid? ScanId,
    DateTimeOffset? ScanCreatedAt,
    ReviewSource Source,
    ChecklistSummary Summary,
    IReadOnlyList<ReviewCriterion> Criteria,
    IReadOnlyList<ReviewMember> Commission,
    IReadOnlyList<ReviewTest> Tests,
    IReadOnlyList<AuditTablePage> Pages,
    ReviewChecks Checks)
{
    /// <summary>The review of an audit; null when the audit is not there or not an audit against the checklist.</summary>
    public static async Task<TurkeyReview?> LoadAsync(EqlioDbContext db, Guid auditId, Guid? projectId, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking()
            .Where(a => a.Id == auditId && (projectId == null || a.ProjectId == projectId))
            .FirstOrDefaultAsync(cancellationToken);
        if (audit is null || audit.Standard != AuditStandard.TurkeyLevelA || TurkeyChecklist.Find(audit.ChecklistVersion) is not { } list)
        {
            return null;
        }

        var project = await db.Projects.AsNoTracking()
            .Where(p => p.Id == audit.ProjectId)
            .Select(p => new { p.Name, p.BaseUrl })
            .FirstAsync(cancellationToken);
        var stored = await db.AuditChecklistAnswers.AsNoTracking()
            .Where(a => a.AuditId == audit.Id)
            .ToDictionaryAsync(a => a.Question, cancellationToken);
        var answers = stored.Values.Where(a => a.Answer is not null).ToDictionary(a => a.Question, a => a.Answer!.Value);
        var evaluated = ChecklistEvaluation.Questions(list, answers);
        var criteria = ChecklistEvaluation.Criteria(list, evaluated);
        var automated = await AutomatedFindings.LoadAsync(db, audit, cancellationToken);
        var members = await db.AuditCommissionMembers.AsNoTracking()
            .Where(m => m.AuditId == audit.Id)
            .OrderBy(m => m.Position)
            .ToListAsync(cancellationToken);
        var tests = await db.AuditReviewTests.AsNoTracking()
            .Where(t => t.AuditId == audit.Id)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);
        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == audit.Id)
            .OrderBy(p => p.Position)
            .Select(p => new AuditTablePage(p.Url, p.Title, p.PageType))
            .ToListAsync(cancellationToken);

        var rows = criteria.Select(c =>
        {
            var wcag = WcagCatalog.Find(c.Criterion.Wcag)!;
            var counts = automated.For(wcag.Number);
            return new ReviewCriterion(
                c.Criterion.Number,
                c.Criterion.Principle,
                wcag.Number,
                wcag.Name("tr"),
                wcag.UnderstandingUrl,
                c.Status,
                AuditStatusRules.Automated(wcag.Automation, counts.Violations, automated.ScanId is not null),
                counts.Violations,
                counts.NeedsReview,
                [
                    .. c.Questions.Select(q =>
                    {
                        var answer = stored.GetValueOrDefault(q.Question.Number);
                        return new ReviewQuestion(
                            q.Question.Number,
                            q.Question.Kind,
                            TurkeyChecklist.Text(q.Question, audit.Platform),
                            q.Question.Branch,
                            q.Question.Exception,
                            q.Answer,
                            q.Result,
                            answer?.Note,
                            answer?.Evidence,
                            answer?.UpdatedAt);
                    }),
                ]);
        }).ToList();

        return new TurkeyReview(
            audit.Id,
            audit.ProjectId,
            project.Name,
            project.BaseUrl,
            audit.Name,
            audit.Date,
            audit.Auditor,
            audit.Institution,
            audit.Platform,
            audit.Status,
            audit.LockedAt,
            automated.ScanId,
            automated.ScanDate,
            new ReviewSource(list.Version, list.Title, list.Publisher, list.SourceUrl, list.DocumentDate, list.AccessedOn),
            ChecklistEvaluation.Summarize(criteria),
            rows,
            [.. members.Select(m => new ReviewMember(m.Id, m.Name, m.Title, m.Unit, m.WebMobileUnit))],
            [.. tests.Select(t => new ReviewTest(t.Id, t.Stage, t.Date, t.PerformedBy, t.DisabilityGroup, t.AssistiveTechnology, t.Tools, t.Result))],
            pages,
            new ReviewChecks(
                ReviewRequirements.CommissionWarnings(members),
                ReviewRequirements.MissingGroups(tests),
                ReviewRequirements.MissingStages(tests)));
    }
}
