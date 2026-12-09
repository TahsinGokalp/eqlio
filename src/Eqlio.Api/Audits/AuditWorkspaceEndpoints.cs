using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Core.Teams;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Eqlio.Api.Audits;

/// <summary>
/// The audit workspace: the test steps of each criterion with a result and note for each, findings, who checks what,
/// the second person's confirmation and retest rounds (see <c>docs/audit-workspace.md</c>). Every change carries the
/// version it was made from; a change made from an older copy is answered with <c>409</c> and the stored value, so
/// nobody's work is overwritten unseen.
/// </summary>
public static class AuditWorkspaceEndpoints
{
    public static void MapAuditWorkspaceEndpoints(this RouteGroupBuilder api)
    {
        var audit = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}").WithTags("Audits");
        audit.MapGet("/workspace", Workspace)
            .WithSummary("The audit workspace: sample pages and criteria with their results, test steps, findings, assignments and confirmations")
            .Produces<WorkspaceDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapGet("/workspace/criteria/{criterion}", WorkspaceCriterion)
            .WithSummary("One criterion in the workspace, on one sample page or as a whole: its test steps and their results, the result, what the scan found, evidence and findings")
            .Produces<WorkspaceCriterionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapPut("/criteria/{criterion}/steps/{step}", SetStep)
            .WithSummary("Set the result and note of a test step on a sample page or for the whole criterion")
            .Produces<StepResultDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapGet("/findings", Findings)
            .WithSummary("The audit's findings")
            .Produces<IReadOnlyList<FindingDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapPost("/criteria/{criterion}/findings", CreateFinding)
            .WithSummary("Record a finding of a criterion: severity, affected users, steps to reproduce, recommendation and the sample pages it is on")
            .Produces<FindingDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPut("/findings/{findingId:long}", UpdateFinding)
            .WithSummary("Replace a finding")
            .Produces<FindingDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPut("/findings/{findingId:long}/retest", RetestFinding)
            .WithSummary("Mark a finding carried over from the previous round as fixed or still there")
            .Produces<FindingDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapDelete("/findings/{findingId:long}", DeleteFinding)
            .WithSummary("Remove a finding")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPut("/assignments", Assign)
            .WithSummary("Give a criterion or a sample page to a person to check, or take it back")
            .Produces<AssignmentDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPost("/criteria/{criterion}/review", Review)
            .WithSummary("Confirm a criterion's results as a second person, who did not record them")
            .Produces<ReviewDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapDelete("/criteria/{criterion}/review", WithdrawReview)
            .WithSummary("Withdraw the confirmation of a criterion")
            .Produces<ReviewDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPost("/retest", StartRetest)
            .WithSummary("Start a retest round of a locked audit: the same standard and sample, the results of criteria that passed, and the findings carried over to be marked fixed or still there")
            .Produces<AuditDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var templates = api.MapGroup("/audit-templates").WithTags("Audits");
        templates.MapGet("", Templates)
            .WithSummary("The audit templates: reusable standards, levels and sample settings for new audits")
            .Produces<IReadOnlyList<AuditTemplateDto>>();
        templates.MapPost("", CreateTemplate)
            .WithSummary("Save an audit template")
            .Produces<AuditTemplateDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
        templates.MapDelete("/{templateId:guid}", DeleteTemplate)
            .WithSummary("Remove an audit template; audits started from it keep their settings")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The answer to a change made from an older copy: the stored value, for the person to compare with theirs.</summary>
    internal static IResult ConflictProblem(object? current) => Results.Problem(
        title: "Someone else changed this after you opened it. Compare the saved version with yours.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "conflict", ["current"] = current });

    /// <summary>
    /// Removes the second person's confirmation of a criterion whose results change, within the same save; the new
    /// results have not been confirmed.
    /// </summary>
    internal static async Task ResultsChangedAsync(EqlioDbContext db, Guid auditId, string criterion, CancellationToken cancellationToken)
    {
        var review = await db.AuditCriterionReviews.FirstOrDefaultAsync(r => r.AuditId == auditId && r.Criterion == criterion, cancellationToken);
        if (review is not null)
        {
            db.AuditCriterionReviews.Remove(review);
        }
    }

    /// <summary>
    /// How many criteria with a result still wait for a second person's confirmation; locking waits for them when the
    /// audit asks for one.
    /// </summary>
    internal static async Task<int> PendingReviewsAsync(EqlioDbContext db, Audit audit, CancellationToken cancellationToken)
    {
        if (!audit.RequireSecondReview)
        {
            return 0;
        }

        var results = await AuditResults.LoadAsync(db, audit.Id, null, cancellationToken);
        var reviewed = await db.AuditCriterionReviews.Where(r => r.AuditId == audit.Id).Select(r => r.Criterion).ToListAsync(cancellationToken);
        return AuditCriteria.For(audit).Count(c => results.Overall(c.Number) != AuditOutcome.NotChecked && !reviewed.Contains(c.Number));
    }

    internal static IResult ReviewPendingProblem(int pending) => Results.Problem(
        title: $"{pending} checked criteria still wait for a second person's confirmation.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "reviewPending", ["pending"] = pending });

    private static async Task<IResult> Workspace(
        Guid id, Guid auditId, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var language = CriterionDto.Language(lang);
        var results = await AuditResults.LoadAsync(db, auditId, null, cancellationToken);
        var users = await UserNamesAsync(db, cancellationToken);
        var assignments = await db.AuditAssignments.AsNoTracking().Where(a => a.AuditId == auditId).ToListAsync(cancellationToken);
        var reviews = await db.AuditCriterionReviews.AsNoTracking().Where(r => r.AuditId == auditId).ToDictionaryAsync(r => r.Criterion, cancellationToken);
        var findings = await db.AuditFindings.AsNoTracking()
            .Where(f => f.AuditId == auditId)
            .GroupBy(f => f.Criterion)
            .Select(g => new { Criterion = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Criterion, g => g.Count, cancellationToken);
        var stepCounts = await db.AuditStepResults.AsNoTracking()
            .Where(r => r.AuditId == auditId && r.Outcome != AuditOutcome.NotChecked)
            .GroupBy(r => new { r.Criterion, r.PageUrl })
            .Select(g => new { g.Key.Criterion, g.Key.PageUrl, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == auditId)
            .OrderBy(p => p.Position)
            .Select(p => new { p.Url, p.Title, p.PageType })
            .ToListAsync(cancellationToken);
        var previous = audit.PreviousAuditId is { } previousId
            ? await db.Audits.AsNoTracking().Where(a => a.Id == previousId).Select(a => a.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        PersonDto? Assignee(string? criterion, string? page) =>
            assignments.FirstOrDefault(a => a.Criterion == criterion && a.PageUrl == page) is { } assignment && users.TryGetValue(assignment.UserId, out var email)
                ? new PersonDto(assignment.UserId, email)
                : null;

        var criteria = AuditCriteria.For(audit)
            .Select(c =>
            {
                var steps = AuditStepCatalog.Current.For(AuditCriteria.Wcag(audit, c.Number));
                return new WorkspaceItemDto(
                    c.Number,
                    c.Name(language),
                    c.Level,
                    results.Overall(c.Number),
                    steps.Count,
                    [.. stepCounts.Where(s => s.Criterion == c.Number).Select(s => new StepProgressDto(s.PageUrl, s.Count))],
                    results.Pages.Count(url => results.OnPage(c.Number, url) is { Outcome: not AuditOutcome.NotChecked }),
                    findings.GetValueOrDefault(c.Number),
                    Assignee(c.Number, null),
                    reviews.TryGetValue(c.Number, out var review) ? Name(users, review.ReviewedBy) : null,
                    AuditCriteria.Clause(audit, c.Number),
                    AuditCriteria.Step(audit, c.Number));
            })
            .ToList();

        return Results.Ok(new WorkspaceDto(
            audit.Id,
            audit.Name,
            audit.Status,
            audit.Standard,
            audit.WcagVersion,
            audit.WcagLevel,
            audit.Locked,
            audit.RequireSecondReview,
            audit.Round,
            audit.PreviousAuditId,
            previous,
            [.. pages.Select(p => new WorkspacePageDto(p.Url, p.Title, p.PageType, Assignee(null, p.Url)))],
            criteria,
            AuditStepCatalog.Current.Version));
    }

    private static async Task<IResult> WorkspaceCriterion(
        Guid id, Guid auditId, string criterion, string? page, string? lang, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || AuditCriteria.Find(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var pageUrl = await SamplePageAsync(db, auditId, page, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        return Results.Ok(await LoadCriterionAsync(db, audit, found, pageUrl, CriterionDto.Language(lang), context.CurrentUser().Id, cancellationToken));
    }

    private static async Task<IResult> SetStep(
        Guid id,
        Guid auditId,
        string criterion,
        string step,
        StepResultRequest request,
        HttpContext context,
        EqlioDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || AuditCriteria.Find(audit, criterion) is not { } found ||
            !AuditStepCatalog.Current.For(AuditCriteria.Wcag(audit, found.Number)).Any(s => s.Id == step))
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var errors = new Dictionary<string, string[]>();
        if (request.Outcome is not { } outcome || !Enum.IsDefined(outcome))
        {
            errors["outcome"] = ["Choose notChecked, pass, fail or notApplicable."];
            outcome = AuditOutcome.NotChecked;
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > AuditResult.NoteMaxLength)
        {
            errors["note"] = [$"Use at most {AuditResult.NoteMaxLength} characters."];
        }

        var pageUrl = await SamplePageAsync(db, auditId, request.PageUrl, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var users = await UserNamesAsync(db, cancellationToken);
        var stored = await db.AuditStepResults.FirstOrDefaultAsync(
            r => r.AuditId == auditId && r.Criterion == found.Number && r.PageUrl == pageUrl && r.Step == step, cancellationToken);
        if (request.Version is { } version && version != (stored?.Version ?? 0))
        {
            return ConflictProblem(StepDto(stored, users));
        }

        if (stored is not null && stored.Outcome == outcome && stored.Note == note)
        {
            return Results.Ok(StepDto(stored, users));
        }

        var now = time.GetUtcNow();
        if (stored is null)
        {
            stored = new AuditStepResult { AuditId = auditId, Criterion = found.Number, PageUrl = pageUrl, Step = step };
            db.AuditStepResults.Add(stored);
        }

        stored.Outcome = outcome;
        stored.Note = note;
        stored.Version++;
        stored.UpdatedBy = context.CurrentUser().Id;
        stored.UpdatedAt = now;
        audit.UpdatedAt = now;
        await ResultsChangedAsync(db, auditId, found.Number, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsRace(exception))
        {
            // Someone saved the same step at the same moment; answer with theirs.
            db.ChangeTracker.Clear();
            var theirs = await db.AuditStepResults.AsNoTracking().FirstOrDefaultAsync(
                r => r.AuditId == auditId && r.Criterion == found.Number && r.PageUrl == pageUrl && r.Step == step, cancellationToken);
            return ConflictProblem(StepDto(theirs, users));
        }

        return Results.Ok(StepDto(stored, users));
    }

    private static async Task<IResult> Findings(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Audits.AnyAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var users = await UserNamesAsync(db, cancellationToken);
        var findings = await db.AuditFindings.AsNoTracking().Where(f => f.AuditId == auditId).OrderBy(f => f.Id).ToListAsync(cancellationToken);
        return Results.Ok(findings.Select(f => FindingDto.From(f, users)).ToList());
    }

    private static async Task<IResult> CreateFinding(
        Guid id, Guid auditId, string criterion, FindingRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || AuditCriteria.Find(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var (valid, errors) = await ValidateAsync(db, auditId, request, cancellationToken);
        if (errors.Count == 0 && await db.AuditFindings.CountAsync(f => f.AuditId == auditId, cancellationToken) >= AuditFinding.MaxPerAudit)
        {
            errors["title"] = [$"An audit can have at most {AuditFinding.MaxPerAudit} findings."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        var userId = context.CurrentUser().Id;
        var finding = new AuditFinding
        {
            AuditId = auditId,
            Criterion = found.Number,
            Title = valid.Title,
            Severity = valid.Severity,
            CreatedBy = userId,
            CreatedAt = now,
        };
        Apply(finding, valid, userId, now);
        db.AuditFindings.Add(finding);
        audit.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        var users = await UserNamesAsync(db, cancellationToken);
        return Results.Created($"/api/projects/{id}/audits/{auditId}/findings/{finding.Id}", FindingDto.From(finding, users));
    }

    private static async Task<IResult> UpdateFinding(
        Guid id, Guid auditId, long findingId, FindingRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, finding) = await FindingAsync(db, id, auditId, findingId, cancellationToken);
        if (audit is null || finding is null)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var users = await UserNamesAsync(db, cancellationToken);
        if (request.Version is { } version && version != finding.Version)
        {
            return ConflictProblem(FindingDto.From(finding, users));
        }

        var (valid, errors) = await ValidateAsync(db, auditId, request, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        Apply(finding, valid, context.CurrentUser().Id, now);
        audit.UpdatedAt = now;
        return await SaveFindingAsync(db, finding, users, cancellationToken);
    }

    private static async Task<IResult> RetestFinding(
        Guid id, Guid auditId, long findingId, FindingRetestRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, finding) = await FindingAsync(db, id, auditId, findingId, cancellationToken);
        if (audit is null || finding is null)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        if (finding.Retest is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["retest"] = ["Only a finding carried over from the previous round is checked again."],
            });
        }

        if (request.Retest is not { } retest || !Enum.IsDefined(retest))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["retest"] = ["Choose pending, fixed or persists."] });
        }

        var users = await UserNamesAsync(db, cancellationToken);
        if (request.Version is { } version && version != finding.Version)
        {
            return ConflictProblem(FindingDto.From(finding, users));
        }

        if (finding.Retest != retest)
        {
            var now = time.GetUtcNow();
            finding.Retest = retest;
            finding.Version++;
            finding.UpdatedBy = context.CurrentUser().Id;
            finding.UpdatedAt = now;
            audit.UpdatedAt = now;
        }

        return await SaveFindingAsync(db, finding, users, cancellationToken);
    }

    private static async Task<IResult> DeleteFinding(Guid id, Guid auditId, long findingId, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, finding) = await FindingAsync(db, id, auditId, findingId, cancellationToken);
        if (audit is null || finding is null)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        db.AuditFindings.Remove(finding);
        audit.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> Assign(
        Guid id, Guid auditId, AssignmentRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var errors = new Dictionary<string, string[]>();
        string? criterion = null;
        string? pageUrl = null;
        if (string.IsNullOrWhiteSpace(request.Criterion) == string.IsNullOrWhiteSpace(request.PageUrl))
        {
            errors["criterion"] = ["Name either a criterion or a sample page."];
        }
        else if (!string.IsNullOrWhiteSpace(request.Criterion))
        {
            criterion = AuditCriteria.Find(audit, request.Criterion.Trim())?.Number;
            if (criterion is null)
            {
                errors["criterion"] = ["Choose a criterion of the audit's standard."];
            }
        }
        else
        {
            pageUrl = await SamplePageAsync(db, auditId, request.PageUrl, errors, cancellationToken);
        }

        if (request.UserId is { } userId)
        {
            var teamId = await db.Projects.Where(p => p.Id == id).Select(p => p.TeamId).FirstAsync(cancellationToken);
            if (!await ProjectAccess.UsersWhoCan(db, teamId, UserRole.Member).AnyAsync(u => u.Id == userId && u.InvitationHash == null, cancellationToken))
            {
                errors["userId"] = ["Choose a person who can work on this project's audits."];
            }
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var stored = await db.AuditAssignments.FirstOrDefaultAsync(
            a => a.AuditId == auditId && a.Criterion == criterion && a.PageUrl == pageUrl, cancellationToken);
        if (request.UserId is { } assignee)
        {
            if (stored is null)
            {
                stored = new AuditAssignment { AuditId = auditId, Criterion = criterion, PageUrl = pageUrl };
                db.AuditAssignments.Add(stored);
            }

            stored.UserId = assignee;
            stored.AssignedBy = context.CurrentUser().Id;
            stored.AssignedAt = time.GetUtcNow();
        }
        else if (stored is not null)
        {
            db.AuditAssignments.Remove(stored);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsRace(exception))
        {
            return ConflictProblem(null);
        }

        var email = request.UserId is { } chosen
            ? await db.Users.Where(u => u.Id == chosen).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken)
            : null;
        return Results.Ok(new AssignmentDto(criterion, pageUrl, request.UserId is { } person && email is not null ? new PersonDto(person, email) : null));
    }

    private static async Task<IResult> Review(
        Guid id, Guid auditId, string criterion, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || AuditCriteria.Find(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var me = context.CurrentUser().Id;
        var users = await UserNamesAsync(db, cancellationToken);
        var (_, reason) = await ReviewStateAsync(db, audit, found.Number, me, cancellationToken);
        if (reason is not null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["review"] = [ReasonText(reason)] });
        }

        var stored = await db.AuditCriterionReviews.FirstOrDefaultAsync(r => r.AuditId == auditId && r.Criterion == found.Number, cancellationToken);
        if (stored is null)
        {
            stored = new AuditCriterionReview { AuditId = auditId, Criterion = found.Number, ReviewedBy = me, ReviewedAt = time.GetUtcNow() };
            db.AuditCriterionReviews.Add(stored);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsRace(exception))
            {
                db.ChangeTracker.Clear();
                stored = await db.AuditCriterionReviews.AsNoTracking().FirstAsync(r => r.AuditId == auditId && r.Criterion == found.Number, cancellationToken);
            }
        }

        return Results.Ok(new ReviewDto(audit.RequireSecondReview, Name(users, stored.ReviewedBy), stored.ReviewedAt, false, "reviewed"));
    }

    private static async Task<IResult> WithdrawReview(
        Guid id, Guid auditId, string criterion, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || AuditCriteria.Find(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        await db.AuditCriterionReviews.Where(r => r.AuditId == auditId && r.Criterion == found.Number).ExecuteDeleteAsync(cancellationToken);
        var (canReview, reason) = await ReviewStateAsync(db, audit, found.Number, context.CurrentUser().Id, cancellationToken);
        return Results.Ok(new ReviewDto(audit.RequireSecondReview, null, null, canReview, reason));
    }

    private static async Task<IResult> StartRetest(
        Guid id, Guid auditId, RetestRequest? request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var previous = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (previous is null)
        {
            return Results.NotFound();
        }

        if (!previous.Locked)
        {
            return Results.Problem(
                title: "Only a completed and locked audit can be checked again in a retest round.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "notLocked" });
        }

        if (previous.Standard == AuditStandard.TurkeyLevelA)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["standard"] = ["A retest round is not available for the Turkish checklist; start a new review instead."],
            });
        }

        var now = time.GetUtcNow();
        var name = string.IsNullOrWhiteSpace(request?.Name) ? $"{previous.Name} – retest {previous.Round + 1}" : request.Name.Trim();
        if (name.Length > Audit.NameMaxLength)
        {
            if (!string.IsNullOrWhiteSpace(request?.Name))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = [$"Use at most {Audit.NameMaxLength} characters."] });
            }

            name = name[..Audit.NameMaxLength];
        }

        var audit = new Audit
        {
            Id = Guid.CreateVersion7(),
            ProjectId = id,
            Name = name,
            Date = request?.Date ?? DateOnly.FromDateTime(now.UtcDateTime),
            WcagVersion = previous.WcagVersion,
            WcagLevel = previous.WcagLevel,
            Auditor = previous.Auditor,
            Status = AuditStatus.Draft,
            Standard = previous.Standard,
            ChecklistVersion = previous.ChecklistVersion,
            Platform = previous.Platform,
            Institution = previous.Institution,
            SampleRandomCount = previous.SampleRandomCount,
            RequireSecondReview = previous.RequireSecondReview,
            PreviousAuditId = previous.Id,
            Round = previous.Round + 1,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var pages = await db.AuditSamplePages.AsNoTracking().Where(p => p.AuditId == previous.Id).OrderBy(p => p.Position).ToListAsync(cancellationToken);
        audit.SamplePages.AddRange(pages.Select(p => new AuditSamplePage
        {
            Url = p.Url, Title = p.Title, PageType = p.PageType, Reason = p.Reason, Note = p.Note, Position = p.Position,
        }));
        db.Audits.Add(audit);

        // Criteria that passed or were not applicable keep their results; failed ones are checked again from scratch.
        var previousResults = await AuditResults.LoadAsync(db, previous.Id, null, cancellationToken);
        var kept = AuditCriteria.For(previous)
            .Where(c => previousResults.Overall(c.Number) is AuditOutcome.Pass or AuditOutcome.NotApplicable)
            .Select(c => c.Number)
            .ToHashSet(StringComparer.Ordinal);
        var results = await db.AuditResults.AsNoTracking()
            .Where(r => r.AuditId == previous.Id && kept.Contains(r.Criterion))
            .ToListAsync(cancellationToken);
        foreach (var result in results.Where(r => r.PageUrl is null || previousResults.Pages.Contains(r.PageUrl)))
        {
            db.AuditResults.Add(new AuditResult
            {
                AuditId = audit.Id,
                Criterion = result.Criterion,
                PageUrl = result.PageUrl,
                Outcome = result.Outcome,
                Note = result.Note,
                Version = 1,
                UpdatedBy = result.UpdatedBy,
                UpdatedAt = result.UpdatedAt,
            });
            db.AuditResultChanges.Add(new AuditResultChange
            {
                AuditId = audit.Id,
                Criterion = result.Criterion,
                PageUrl = result.PageUrl,
                Outcome = result.Outcome,
                NoteChanged = result.Note is not null,
                UserId = result.UpdatedBy,
                ChangedAt = result.UpdatedAt,
            });
        }

        // The previous round's findings that were not fixed there are checked again.
        var findings = await db.AuditFindings.AsNoTracking()
            .Where(f => f.AuditId == previous.Id && f.Retest != FindingRetest.Fixed)
            .OrderBy(f => f.Id)
            .ToListAsync(cancellationToken);
        var userId = context.CurrentUser().Id;
        foreach (var finding in findings)
        {
            db.AuditFindings.Add(new AuditFinding
            {
                AuditId = audit.Id,
                Criterion = finding.Criterion,
                Title = finding.Title,
                Severity = finding.Severity,
                AffectedUsers = [.. finding.AffectedUsers],
                StepsToReproduce = finding.StepsToReproduce,
                Recommendation = finding.Recommendation,
                Pages = [.. finding.Pages],
                PreviousId = finding.Id,
                Retest = FindingRetest.Pending,
                Version = 1,
                CreatedBy = userId,
                CreatedAt = now,
                UpdatedBy = userId,
                UpdatedAt = now,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{id}/audits/{audit.Id}", await AuditDto.LoadAsync(db, audit.Id, cancellationToken));
    }

    private static async Task<IResult> Templates(EqlioDbContext db, CancellationToken cancellationToken) =>
        Results.Ok(await db.AuditTemplates.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new AuditTemplateDto(
                t.Id, t.Name, t.Standard, t.WcagVersion, t.WcagLevel, t.ChecklistVersion, t.Platform, t.RandomCount, t.RequireSecondReview, t.CreatedAt))
            .ToListAsync(cancellationToken));

    private static async Task<IResult> CreateTemplate(
        AuditTemplateRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var audit = new AuditRequest(
            name, null, request.WcagVersion, request.WcagLevel, null, null, request.Standard, request.Platform, null, request.ChecklistVersion);
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        audit.TryValidate(WcagCatalog.Versions[^1], "AA", today, null, out var valid, out var errors, null);
        if (name.Length > AuditTemplate.NameMaxLength)
        {
            errors["name"] = [$"Enter a name of at most {AuditTemplate.NameMaxLength} characters."];
        }

        if (request.RandomCount is < 0 or > SampleSuggester.MaxRandomCount)
        {
            errors["randomCount"] = [$"Choose 0 to {SampleSuggester.MaxRandomCount} random pages."];
        }

        if (errors.Count == 0 && await db.AuditTemplates.AnyAsync(t => t.Name == name, cancellationToken))
        {
            errors["name"] = ["A template with this name exists already."];
        }

        if (errors.Count == 0 && await db.AuditTemplates.CountAsync(cancellationToken) >= AuditTemplate.MaxCount)
        {
            errors["name"] = [$"There can be at most {AuditTemplate.MaxCount} templates."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var template = new AuditTemplate
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            Standard = valid.Standard,
            WcagVersion = valid.WcagVersion,
            WcagLevel = valid.WcagLevel,
            ChecklistVersion = valid.ChecklistVersion,
            Platform = valid.Platform ?? AuditPlatform.Web,
            RandomCount = request.RandomCount,
            RequireSecondReview = request.RequireSecondReview ?? false,
            CreatedBy = context.CurrentUser().Id,
            CreatedAt = time.GetUtcNow(),
        };
        db.AuditTemplates.Add(template);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsRace(exception))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["A template with this name exists already."] });
        }

        return Results.Created($"/api/audit-templates/{template.Id}", new AuditTemplateDto(
            template.Id, template.Name, template.Standard, template.WcagVersion, template.WcagLevel, template.ChecklistVersion,
            template.Platform, template.RandomCount, template.RequireSecondReview, template.CreatedAt));
    }

    private static async Task<IResult> DeleteTemplate(Guid templateId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.AuditTemplates.Where(t => t.Id == templateId).ExecuteDeleteAsync(cancellationToken) == 0
            ? Results.NotFound()
            : Results.NoContent();

    private static async Task<WorkspaceCriterionDto> LoadCriterionAsync(
        EqlioDbContext db, Audit audit, WcagCriterion criterion, string? pageUrl, string language, Guid me, CancellationToken cancellationToken)
    {
        var users = await UserNamesAsync(db, cancellationToken);
        var results = await AuditResults.LoadAsync(db, audit.Id, criterion.Number, cancellationToken);
        var wcag = AuditCriteria.Wcag(audit, criterion.Number);
        var automated = await AutomatedFindings.LoadAsync(db, audit, cancellationToken);
        var counts = automated.For(wcag);
        var stored = await db.AuditStepResults.AsNoTracking()
            .Where(r => r.AuditId == audit.Id && r.Criterion == criterion.Number && r.PageUrl == pageUrl)
            .ToDictionaryAsync(r => r.Step, cancellationToken);
        var steps = AuditStepCatalog.Current.For(wcag)
            .Select(s => new WorkspaceStepDto(s.Id, s.Tools, StepDto(stored.GetValueOrDefault(s.Id), users)))
            .ToList();
        var evidence = await db.AuditEvidence.AsNoTracking()
            .Where(e => e.AuditId == audit.Id && e.Criterion == criterion.Number && e.PageUrl == pageUrl)
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
        var findings = await db.AuditFindings.AsNoTracking()
            .Where(f => f.AuditId == audit.Id && f.Criterion == criterion.Number)
            .OrderBy(f => f.Id)
            .ToListAsync(cancellationToken);
        var assignment = await db.AuditAssignments.AsNoTracking()
            .Where(a => a.AuditId == audit.Id && a.Criterion == criterion.Number)
            .Select(a => (Guid?)a.UserId)
            .FirstOrDefaultAsync(cancellationToken);
        var checkedBy = await AuditRounds.CheckedByAsync(db, audit.Id, cancellationToken);
        var review = await db.AuditCriterionReviews.AsNoTracking()
            .FirstOrDefaultAsync(r => r.AuditId == audit.Id && r.Criterion == criterion.Number, cancellationToken);
        var (canReview, reason) = review is null
            ? await ReviewStateAsync(db, audit, criterion.Number, me, cancellationToken)
            : (false, "reviewed");

        var result = pageUrl is null ? results.Own(criterion.Number) : results.OnPage(criterion.Number, pageUrl);
        var issues = pageUrl is null ? counts.Issues : counts.IssuesOn(pageUrl);
        var onPage = pageUrl is null ? new AutomatedCountDto(counts.Violations, counts.NeedsReview) : counts.OnPage(pageUrl);

        return new WorkspaceCriterionDto(
            criterion.Number,
            criterion.Name(language),
            criterion.Level,
            wcag,
            criterion.UnderstandingUrl,
            audit.Locked,
            pageUrl,
            steps,
            StepOutcomes.Suggested([.. steps.Select(s => s.Result.Outcome)]),
            StepDto(result, users),
            results.Overall(criterion.Number),
            new AutomatedDto(automated.ScanId, automated.ScanDate, onPage.Violations, onPage.NeedsReview, [.. issues.Take(AuditChecklistEndpoints.AutomatedIssueLimit)]),
            [
                .. evidence.Select(e => new EvidenceDto(
                    e.Id, e.Kind, e.PageUrl, e.Value, e.Note, e.ContentType, e.FileSize, Name(users, e.CreatedBy), e.CreatedAt, e.Step)),
            ],
            [.. findings.Select(f => FindingDto.From(f, users))],
            new ReviewDto(audit.RequireSecondReview, review is null ? null : Name(users, review.ReviewedBy), review?.ReviewedAt, canReview, reason),
            assignment is { } assignee && users.TryGetValue(assignee, out var email) ? new PersonDto(assignee, email) : null,
            [.. checkedBy[criterion.Number]]);
    }

    /// <summary>
    /// Whether this person can confirm a criterion's results: it must have a result, and they must not have recorded
    /// any of its results or test steps themselves.
    /// </summary>
    private static async Task<(bool CanReview, string? Reason)> ReviewStateAsync(
        EqlioDbContext db, Audit audit, string criterion, Guid me, CancellationToken cancellationToken)
    {
        var results = await AuditResults.LoadAsync(db, audit.Id, criterion, cancellationToken);
        if (results.Overall(criterion) == AuditOutcome.NotChecked)
        {
            return (false, "notChecked");
        }

        var recorded = await db.AuditResultChanges.AnyAsync(c => c.AuditId == audit.Id && c.Criterion == criterion && c.UserId == me, cancellationToken)
            || await db.AuditStepResults.AnyAsync(r => r.AuditId == audit.Id && r.Criterion == criterion && r.UpdatedBy == me, cancellationToken);
        return recorded ? (false, "ownResults") : (true, null);
    }

    private static string ReasonText(string reason) => reason switch
    {
        "notChecked" => "Only a criterion with a result can be confirmed.",
        "ownResults" => "The second person confirms results someone else recorded; you recorded results of this criterion.",
        _ => "The criterion cannot be confirmed.",
    };

    private static async Task<(Audit? Audit, AuditFinding? Finding)> FindingAsync(
        EqlioDbContext db, Guid projectId, Guid auditId, long findingId, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == projectId, cancellationToken);
        var finding = audit is null
            ? null
            : await db.AuditFindings.FirstOrDefaultAsync(f => f.Id == findingId && f.AuditId == auditId, cancellationToken);
        return (audit, finding);
    }

    private static async Task<IResult> SaveFindingAsync(EqlioDbContext db, AuditFinding finding, Dictionary<Guid, string> users, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var theirs = await db.AuditFindings.AsNoTracking().FirstOrDefaultAsync(f => f.Id == finding.Id, cancellationToken);
            return ConflictProblem(theirs is null ? null : FindingDto.From(theirs, users));
        }

        return Results.Ok(FindingDto.From(finding, users));
    }

    private sealed record ValidFinding(
        string Title, string Severity, List<string> AffectedUsers, string? StepsToReproduce, string? Recommendation, List<string> Pages);

    private static async Task<(ValidFinding Valid, Dictionary<string, string[]> Errors)> ValidateAsync(
        EqlioDbContext db, Guid auditId, FindingRequest request, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var title = request.Title?.Trim() ?? string.Empty;
        if (title.Length is 0 or > AuditFinding.TitleMaxLength)
        {
            errors["title"] = [$"Enter a description of at most {AuditFinding.TitleMaxLength} characters."];
        }

        var severity = request.Severity ?? "serious";
        if (!AuditFinding.Severities.Contains(severity))
        {
            errors["severity"] = ["Choose critical, serious, moderate or minor."];
        }

        var affected = (request.AffectedUsers ?? []).Distinct().ToList();
        if (affected.Any(g => !AuditFinding.UserGroups.Contains(g)))
        {
            errors["affectedUsers"] = [$"Choose from: {string.Join(", ", AuditFinding.UserGroups)}."];
        }

        string? Text(string? value, string field)
        {
            var text = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (text?.Length > AuditFinding.TextMaxLength)
            {
                errors[field] = [$"Use at most {AuditFinding.TextMaxLength} characters."];
            }

            return text;
        }

        var steps = Text(request.StepsToReproduce, "stepsToReproduce");
        var recommendation = Text(request.Recommendation, "recommendation");

        var sample = await db.AuditSamplePages.AsNoTracking().Where(p => p.AuditId == auditId).OrderBy(p => p.Position).Select(p => p.Url).ToListAsync(cancellationToken);
        var pages = new List<string>();
        foreach (var page in request.Pages ?? [])
        {
            if (ScanUrl.TryNormalize(page, out var url) && sample.Contains(url))
            {
                if (!pages.Contains(url))
                {
                    pages.Add(url);
                }
            }
            else
            {
                errors["pages"] = ["Choose pages of the audit's sample."];
            }
        }

        // Kept in the sample's order.
        pages = [.. sample.Where(pages.Contains)];
        return (new ValidFinding(title, severity, [.. AuditFinding.UserGroups.Where(affected.Contains)], steps, recommendation, pages), errors);
    }

    private static void Apply(AuditFinding finding, ValidFinding valid, Guid userId, DateTimeOffset now)
    {
        finding.Title = valid.Title;
        finding.Severity = valid.Severity;
        finding.AffectedUsers = valid.AffectedUsers;
        finding.StepsToReproduce = valid.StepsToReproduce;
        finding.Recommendation = valid.Recommendation;
        finding.Pages = valid.Pages;
        finding.Version++;
        finding.UpdatedBy = userId;
        finding.UpdatedAt = now;
    }

    internal static StepResultDto StepDto(AuditStepResult? result, Dictionary<Guid, string> users) =>
        new(result?.Outcome ?? AuditOutcome.NotChecked, result?.Note, result?.Version ?? 0, result is null ? null : Name(users, result.UpdatedBy), result?.UpdatedAt);

    private static StepResultDto StepDto(AuditResult? result, Dictionary<Guid, string> users) =>
        new(result?.Outcome ?? AuditOutcome.NotChecked, result?.Note, result?.Version ?? 0, result is null ? null : Name(users, result.UpdatedBy), result?.UpdatedAt);

    /// <summary>A unique index or a version check refused the save: someone else saved at the same moment.</summary>
    internal static bool IsRace(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static async Task<string?> SamplePageAsync(
        EqlioDbContext db, Guid auditId, string? pageUrl, Dictionary<string, string[]> errors, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pageUrl))
        {
            return null;
        }

        if (ScanUrl.TryNormalize(pageUrl, out var url) &&
            await db.AuditSamplePages.AnyAsync(p => p.AuditId == auditId && p.Url == url, cancellationToken))
        {
            return url;
        }

        errors["pageUrl"] = ["Choose a page of the audit's sample."];
        return null;
    }

    internal static async Task<Dictionary<Guid, string>> UserNamesAsync(EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Email != null)
            .Select(u => new { u.Id, u.Email })
            .ToDictionaryAsync(u => u.Id, u => u.Email!, cancellationToken);

    private static string? Name(Dictionary<Guid, string> users, Guid? id) => id is { } key ? users.GetValueOrDefault(key) : null;
}

/// <param name="PageUrl">A page of the sample; left out or empty, the step for the whole criterion.</param>
/// <param name="Outcome">notChecked, pass, fail or notApplicable.</param>
/// <param name="Version">
/// The version the change was made from (0 for a step without a result). When it is not the stored one, nothing is
/// saved and the answer is <c>409</c> with the stored result as <c>current</c>. Left out, the change is saved anyway.
/// </param>
public record StepResultRequest(string? PageUrl, AuditOutcome? Outcome, string? Note, int? Version);

/// <param name="Version">Rises with every change; send it back with the next change.</param>
public record StepResultDto(AuditOutcome Outcome, string? Note, int Version, string? UpdatedBy, DateTimeOffset? UpdatedAt);

public record PersonDto(Guid Id, string Email);

/// <param name="PageUrl">The sample page; empty for the steps of the whole criterion.</param>
/// <param name="Answered">Steps with a result other than notChecked.</param>
public record StepProgressDto(string? PageUrl, int Answered);

/// <param name="Steps">How many test steps the criterion has; 0 for one without steps (Level AAA, or a clause checked by hand).</param>
/// <param name="StepProgress">The steps answered, page by page.</param>
/// <param name="PagesChecked">Sample pages with a result.</param>
/// <param name="ReviewedBy">Who confirmed its results as the second person.</param>
public record WorkspaceItemDto(
    string Number,
    string Name,
    string Level,
    AuditOutcome Outcome,
    int Steps,
    IReadOnlyList<StepProgressDto> StepProgress,
    int PagesChecked,
    int Findings,
    PersonDto? Assignee,
    string? ReviewedBy,
    string? Clause,
    string? Step);

public record WorkspacePageDto(string Url, string? Title, SamplePageType PageType, PersonDto? Assignee);

/// <param name="Round">1 for a first audit, one more for each retest round.</param>
/// <param name="PreviousAuditId">For a retest round, the audit it checks again.</param>
/// <param name="StepsVersion">The version of the test steps' content.</param>
public record WorkspaceDto(
    Guid AuditId,
    string Name,
    AuditStatus Status,
    AuditStandard Standard,
    string WcagVersion,
    string WcagLevel,
    bool Locked,
    bool RequireSecondReview,
    int Round,
    Guid? PreviousAuditId,
    string? PreviousName,
    IReadOnlyList<WorkspacePageDto> Pages,
    IReadOnlyList<WorkspaceItemDto> Criteria,
    int StepsVersion);

/// <param name="Tools">What the step is done with.</param>
public record WorkspaceStepDto(string Id, IReadOnlyList<string> Tools, StepResultDto Result);

/// <param name="Required">Whether the audit needs a second person to confirm each checked criterion.</param>
/// <param name="CanReview">Whether the signed-in person can confirm it now.</param>
/// <param name="Reason">Why not: <c>notChecked</c>, <c>ownResults</c> or <c>reviewed</c>.</param>
public record ReviewDto(bool Required, string? ReviewedBy, DateTimeOffset? ReviewedAt, bool CanReview, string? Reason);

/// <param name="Wcag">The WCAG success criterion whose test steps it takes.</param>
/// <param name="PageUrl">The sample page shown; empty for the whole criterion.</param>
/// <param name="Suggested">What the steps add up to: a failed step fails; once all are answered, a pass passes.</param>
/// <param name="Result">The result for the page, or for the whole criterion.</param>
/// <param name="Outcome">The criterion's overall result.</param>
/// <param name="Automated">What the scan found for the criterion on the page, or on the whole site.</param>
/// <param name="Evidence">Evidence of the criterion on the page, or of the whole criterion.</param>
/// <param name="CheckedBy">Everyone who recorded a result or test step of it.</param>
public record WorkspaceCriterionDto(
    string Number,
    string Name,
    string Level,
    string Wcag,
    string? UnderstandingUrl,
    bool Locked,
    string? PageUrl,
    IReadOnlyList<WorkspaceStepDto> Steps,
    AuditOutcome Suggested,
    StepResultDto Result,
    AuditOutcome Outcome,
    AutomatedDto Automated,
    IReadOnlyList<EvidenceDto> Evidence,
    IReadOnlyList<FindingDto> Findings,
    ReviewDto Review,
    PersonDto? Assignee,
    IReadOnlyList<string> CheckedBy);

/// <param name="Severity">critical, serious (the default), moderate or minor.</param>
/// <param name="AffectedUsers">blind, lowVision, colourVision, hearing, mobility, cognitive, speech, seizures.</param>
/// <param name="Pages">Pages of the sample it is on; empty for the whole site.</param>
/// <param name="Version">For a change, the version it was made from; see <see cref="StepResultRequest"/>.</param>
public record FindingRequest(
    string? Title,
    string? Severity,
    IReadOnlyList<string>? AffectedUsers,
    string? StepsToReproduce,
    string? Recommendation,
    IReadOnlyList<string>? Pages,
    int? Version);

/// <param name="Retest">pending, fixed or persists.</param>
public record FindingRetestRequest(FindingRetest? Retest, int? Version);

/// <param name="PreviousId">The finding of the previous round it was carried over from.</param>
/// <param name="Retest">For a finding carried over: pending, fixed or persists.</param>
public record FindingDto(
    long Id,
    string Criterion,
    string Title,
    string Severity,
    IReadOnlyList<string> AffectedUsers,
    string? StepsToReproduce,
    string? Recommendation,
    IReadOnlyList<string> Pages,
    long? PreviousId,
    FindingRetest? Retest,
    int Version,
    string? CreatedBy,
    DateTimeOffset CreatedAt,
    string? UpdatedBy,
    DateTimeOffset UpdatedAt)
{
    internal static FindingDto From(AuditFinding f, Dictionary<Guid, string> users) => new(
        f.Id,
        f.Criterion,
        f.Title,
        f.Severity,
        f.AffectedUsers,
        f.StepsToReproduce,
        f.Recommendation,
        f.Pages,
        f.PreviousId,
        f.Retest,
        f.Version,
        f.CreatedBy is { } c ? users.GetValueOrDefault(c) : null,
        f.CreatedAt,
        f.UpdatedBy is { } u ? users.GetValueOrDefault(u) : null,
        f.UpdatedAt);
}

/// <param name="Criterion">The criterion to assign; leave out for a page.</param>
/// <param name="PageUrl">The sample page to assign; leave out for a criterion.</param>
/// <param name="UserId">Who checks it; left out, the assignment is removed.</param>
public record AssignmentRequest(string? Criterion, string? PageUrl, Guid? UserId);

public record AssignmentDto(string? Criterion, string? PageUrl, PersonDto? Assignee);

/// <param name="Name">Left out, the previous round's name with the round number.</param>
/// <param name="Date">Left out, today.</param>
public record RetestRequest(string? Name, DateOnly? Date);

/// <param name="RandomCount">How many random pages a suggested sample takes, 0 to 50.</param>
public record AuditTemplateRequest(
    string? Name,
    AuditStandard? Standard,
    string? WcagVersion,
    string? WcagLevel,
    string? ChecklistVersion,
    AuditPlatform? Platform,
    int? RandomCount,
    bool? RequireSecondReview);

public record AuditTemplateDto(
    Guid Id,
    string Name,
    AuditStandard Standard,
    string WcagVersion,
    string WcagLevel,
    string? ChecklistVersion,
    AuditPlatform Platform,
    int? RandomCount,
    bool RequireSecondReview,
    DateTimeOffset CreatedAt);
