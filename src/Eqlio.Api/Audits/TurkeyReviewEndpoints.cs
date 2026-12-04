using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>
/// An audit against the Turkish Level A checklist: the answer to each question, the review commission and the tests of
/// the three stages (see <c>docs/turkey-checklist.md</c>).
/// </summary>
public static class TurkeyReviewEndpoints
{
    public static void MapTurkeyReviewEndpoints(this RouteGroupBuilder api)
    {
        var review = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}/review").WithTags("Audits");
        review.MapGet("", Review)
            .WithSummary("The checklist's questions with their answers and what they come to, the scan's findings, the commission and the tests")
            .Produces<TurkeyReview>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        review.MapPut("/questions/{number:int}", Answer)
            .WithSummary("Answer a question: yes, no or not applicable, with an explanation and evidence")
            .Produces<TurkeyReview>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        review.MapPut("/commission", SaveCommission)
            .WithSummary("Replace the members of the review commission")
            .Produces<TurkeyReview>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        review.MapPost("/tests", AddTest)
            .WithSummary("Record a test: automated, manual or with a user with a disability")
            .Produces<TurkeyReview>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        review.MapPut("/tests/{testId:long}", UpdateTest)
            .WithSummary("Change a recorded test")
            .Produces<TurkeyReview>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        review.MapDelete("/tests/{testId:long}", DeleteTest)
            .WithSummary("Remove a recorded test")
            .Produces<TurkeyReview>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Review(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await TurkeyReview.LoadAsync(db, auditId, id, cancellationToken) is { } review ? Results.Ok(review) : Results.NotFound();

    /// <summary>The audit when it is one against the checklist; the result to answer otherwise.</summary>
    private static async Task<(Audit? Audit, IResult? Problem)> FindAsync(
        Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(
            a => a.Id == auditId && a.ProjectId == id && a.Standard == AuditStandard.TurkeyLevelA, cancellationToken);
        if (audit is null || TurkeyChecklist.Find(audit.ChecklistVersion) is null)
        {
            return (null, Results.NotFound());
        }

        return audit.Locked ? (audit, AuditChecklistEndpoints.LockedProblem()) : (audit, null);
    }

    private static async Task<IResult> Answer(
        Guid id,
        Guid auditId,
        int number,
        ChecklistAnswerRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        if (TurkeyChecklist.Find(audit!.ChecklistVersion)!.Question(number) is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        if (request.Answer is { } given && !Enum.IsDefined(given))
        {
            errors["answer"] = ["Choose yes, no or notApplicable, or leave it out."];
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > AuditChecklistAnswer.NoteMaxLength)
        {
            errors["note"] = [$"Use at most {AuditChecklistAnswer.NoteMaxLength} characters."];
        }
        else if (request.Answer == ChecklistAnswer.NotApplicable && note is null)
        {
            errors["note"] = ["Explain why the question does not apply."];
        }

        var evidence = string.IsNullOrWhiteSpace(request.Evidence) ? null : request.Evidence.Trim();
        if (evidence?.Length > AuditChecklistAnswer.EvidenceMaxLength)
        {
            errors["evidence"] = [$"Use at most {AuditChecklistAnswer.EvidenceMaxLength} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        var stored = await db.AuditChecklistAnswers.FirstOrDefaultAsync(a => a.AuditId == audit.Id && a.Question == number, cancellationToken);
        if (request.Answer is null && note is null && evidence is null)
        {
            if (stored is not null)
            {
                db.AuditChecklistAnswers.Remove(stored);
            }
        }
        else
        {
            if (stored is null)
            {
                stored = new AuditChecklistAnswer { AuditId = audit.Id, Question = number };
                db.AuditChecklistAnswers.Add(stored);
            }

            stored.Answer = request.Answer;
            stored.Note = note;
            stored.Evidence = evidence;
            stored.UpdatedBy = UserId(context, users);
            stored.UpdatedAt = now;
        }

        audit.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await TurkeyReview.LoadAsync(db, audit.Id, id, cancellationToken));
    }

    private static async Task<IResult> SaveCommission(
        Guid id, Guid auditId, CommissionRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        if (!request.TryValidate(out var members, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        await db.AuditCommissionMembers.Where(m => m.AuditId == audit!.Id).ExecuteDeleteAsync(cancellationToken);
        db.AuditCommissionMembers.AddRange(members.Select((m, i) => new AuditCommissionMember
        {
            AuditId = audit!.Id,
            Position = i,
            Name = m.Name,
            Title = m.Title,
            Unit = m.Unit,
            WebMobileUnit = m.WebMobileUnit,
        }));
        audit!.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await TurkeyReview.LoadAsync(db, audit.Id, id, cancellationToken));
    }

    private static async Task<IResult> AddTest(
        Guid id, Guid auditId, ReviewTestRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        if (!request.TryValidate(out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.AuditReviewTests.CountAsync(t => t.AuditId == audit!.Id, cancellationToken) >= AuditReviewTest.MaxPerAudit)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["stage"] = [$"An audit can have at most {AuditReviewTest.MaxPerAudit} tests."],
            });
        }

        var now = time.GetUtcNow();
        var test = new AuditReviewTest { AuditId = audit!.Id, PerformedBy = string.Empty, CreatedAt = now };
        request.ApplyTo(test);
        db.AuditReviewTests.Add(test);
        audit.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/projects/{id}/audits/{audit.Id}/review",
            await TurkeyReview.LoadAsync(db, audit.Id, id, cancellationToken));
    }

    private static async Task<IResult> UpdateTest(
        Guid id, Guid auditId, long testId, ReviewTestRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var test = await db.AuditReviewTests.FirstOrDefaultAsync(t => t.Id == testId && t.AuditId == audit!.Id, cancellationToken);
        if (test is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        request.ApplyTo(test);
        audit!.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await TurkeyReview.LoadAsync(db, audit.Id, id, cancellationToken));
    }

    private static async Task<IResult> DeleteTest(
        Guid id, Guid auditId, long testId, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var deleted = await db.AuditReviewTests.Where(t => t.Id == testId && t.AuditId == audit!.Id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        audit!.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await TurkeyReview.LoadAsync(db, audit.Id, id, cancellationToken));
    }

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;
}

/// <param name="Answer"><c>yes</c>, <c>no</c> or <c>notApplicable</c>; left out, the question has no answer.</param>
/// <param name="Note">The explanation; required for <c>notApplicable</c>. Replaces the stored one; empty removes it.</param>
/// <param name="Evidence">Addresses, element selectors, screen or file names, as text. Replaces the stored one.</param>
public record ChecklistAnswerRequest(ChecklistAnswer? Answer, string? Note, string? Evidence);

/// <param name="WebMobileUnit">Whether the member works in the unit responsible for the websites and mobile applications.</param>
public record CommissionMemberRequest(string? Name, string? Title, string? Unit, bool? WebMobileUnit);

/// <summary>The whole commission, replacing the stored one. Fewer than three members are kept, with a warning.</summary>
public record CommissionRequest(IReadOnlyList<CommissionMemberRequest>? Members)
{
    public sealed record Valid(string Name, string? Title, string? Unit, bool WebMobileUnit);

    public bool TryValidate(out List<Valid> members, out Dictionary<string, string[]> errors)
    {
        errors = [];
        members = [];
        var given = Members ?? [];
        if (given.Count > AuditCommissionMember.MaxPerAudit)
        {
            errors["members"] = [$"Enter at most {AuditCommissionMember.MaxPerAudit} members."];
            return false;
        }

        for (var i = 0; i < given.Count; i++)
        {
            var member = given[i];
            var name = member.Name?.Trim() ?? string.Empty;
            var title = string.IsNullOrWhiteSpace(member.Title) ? null : member.Title.Trim();
            var unit = string.IsNullOrWhiteSpace(member.Unit) ? null : member.Unit.Trim();
            if (name.Length is 0 or > AuditCommissionMember.NameMaxLength)
            {
                errors[$"members[{i}].name"] = [$"Enter a name of at most {AuditCommissionMember.NameMaxLength} characters."];
            }

            if (title?.Length > AuditCommissionMember.TitleMaxLength)
            {
                errors[$"members[{i}].title"] = [$"Use at most {AuditCommissionMember.TitleMaxLength} characters."];
            }

            if (unit?.Length > AuditCommissionMember.UnitMaxLength)
            {
                errors[$"members[{i}].unit"] = [$"Use at most {AuditCommissionMember.UnitMaxLength} characters."];
            }

            members.Add(new Valid(name, title, unit, member.WebMobileUnit ?? false));
        }

        return errors.Count == 0;
    }
}

/// <param name="Stage"><c>automated</c>, <c>manual</c> or <c>user</c> (a test with a user with a disability).</param>
/// <param name="PerformedBy">Who did the test; for a user test, the participant as the institution names them.</param>
/// <param name="DisabilityGroup">
/// Required for a user test: <c>visual</c>, <c>hearing</c>, <c>physical</c> (required by the directive),
/// <c>cognitive</c>, <c>autism</c>, <c>specificLearning</c> or <c>colourBlindness</c> (recommended).
/// </param>
public record ReviewTestRequest(
    ReviewStage? Stage,
    DateOnly? Date,
    string? PerformedBy,
    DisabilityGroup? DisabilityGroup,
    string? AssistiveTechnology,
    string? Tools,
    string? Result)
{
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        errors = [];
        if (Stage is not { } stage || !Enum.IsDefined(stage))
        {
            errors["stage"] = ["Choose automated, manual or user."];
        }

        if (Date is null)
        {
            errors["date"] = ["Enter the day of the test."];
        }

        var by = PerformedBy?.Trim() ?? string.Empty;
        if (by.Length is 0 or > AuditReviewTest.TextMaxLength)
        {
            errors["performedBy"] = [$"Enter who did the test, in at most {AuditReviewTest.TextMaxLength} characters."];
        }

        if (Stage == ReviewStage.User && (DisabilityGroup is not { } group || !Enum.IsDefined(group)))
        {
            errors["disabilityGroup"] = ["Choose the participant's disability group."];
        }
        else if (Stage != ReviewStage.User && DisabilityGroup is not null)
        {
            errors["disabilityGroup"] = ["A disability group belongs to a user test only."];
        }

        foreach (var (field, value) in new[] { ("assistiveTechnology", AssistiveTechnology), ("tools", Tools) })
        {
            if (value?.Trim().Length > AuditReviewTest.TextMaxLength)
            {
                errors[field] = [$"Use at most {AuditReviewTest.TextMaxLength} characters."];
            }
        }

        if (Result?.Trim().Length > AuditReviewTest.ResultMaxLength)
        {
            errors["result"] = [$"Use at most {AuditReviewTest.ResultMaxLength} characters."];
        }

        return errors.Count == 0;
    }

    public void ApplyTo(AuditReviewTest test)
    {
        test.Stage = Stage!.Value;
        test.Date = Date!.Value;
        test.PerformedBy = PerformedBy!.Trim();
        test.DisabilityGroup = Stage == ReviewStage.User ? DisabilityGroup : null;
        test.AssistiveTechnology = Stage == ReviewStage.User ? Clean(AssistiveTechnology) : null;
        test.Tools = Clean(Tools);
        test.Result = Clean(Result);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
