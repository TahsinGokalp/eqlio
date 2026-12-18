using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>
/// The assistive technology and user test sessions of an audit, for every standard: who tested with what, the tasks
/// tried and how each went, observations, evidence files and issues recorded from observations (see
/// <c>docs/user-tests.md</c>). A participant's disability category is kept only with recorded consent.
/// </summary>
public static class UserTestEndpoints
{
    public static void MapUserTestEndpoints(this RouteGroupBuilder api)
    {
        var tests = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}/user-tests").WithTags("Audits");
        tests.MapGet("", List)
            .WithSummary("The audit's assistive technology and user test sessions, with the coverage of assistive technology and browser combinations")
            .Produces<UserTestListDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        tests.MapPost("", Create)
            .WithSummary("Record a test session: tester, assistive technology, browser, system, device, tasks and observations")
            .Produces<TestSessionDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        tests.MapGet("/{sessionId:long}", Show)
            .WithSummary("One test session with its tasks, evidence files and the issues recorded from it")
            .Produces<TestSessionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        tests.MapPut("/{sessionId:long}", Update)
            .WithSummary("Change a test session; the tasks sent replace the stored ones (a task keeps its id when sent with it)")
            .Produces<TestSessionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        tests.MapDelete("/{sessionId:long}", Delete)
            .WithSummary("Delete a test session with its tasks, files and personal data; issues recorded from it stay")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        tests.MapPost("/{sessionId:long}/files", AddFile)
            .WithSummary("Add an evidence file to a test session: a PNG, JPEG or WebP image of up to 10 MB")
            .Accepts<TestFileForm>("multipart/form-data")
            .Produces<TestSessionDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        tests.MapGet("/{sessionId:long}/files/{fileId:long}", FileDownload)
            .WithSummary("An evidence file of a test session")
            .Produces(StatusCodes.Status200OK, contentType: "image/png")
            .ProducesProblem(StatusCodes.Status404NotFound);
        tests.MapDelete("/{sessionId:long}/files/{fileId:long}", DeleteFile)
            .WithSummary("Remove an evidence file of a test session")
            .Produces<TestSessionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        tests.MapPost("/{sessionId:long}/issues", CreateIssue)
            .WithSummary("Record an issue of the project from an observation of the session, against a success criterion of the audit; also once the audit is locked")
            .Produces<TestSessionDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var sessions = await db.AuditTestSessions.AsNoTracking()
            .Where(s => s.AuditId == auditId)
            .Include(s => s.Tasks)
            .Include(s => s.Files)
            .OrderBy(s => s.Date)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);
        var ids = sessions.Select(s => s.Id).ToList();
        var issues = await db.Issues.AsNoTracking()
            .Where(i => i.TestSessionId != null && ids.Contains(i.TestSessionId.Value))
            .GroupBy(i => i.TestSessionId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var summary = UserTestSummary.From(sessions, nameTesters: true);
        return Results.Ok(new UserTestListDto(
            audit.Locked,
            [
                .. sessions.Select(s => new TestSessionSummaryDto(
                    s.Id,
                    s.Date,
                    s.Tester,
                    s.Participant,
                    s.AssistiveTechnology,
                    s.AssistiveTechnologyName,
                    s.AssistiveTechnologyVersion,
                    s.Browser,
                    s.OperatingSystem,
                    s.Device,
                    s.Tasks.Count,
                    s.Tasks.Count(t => t.Outcome == TestTaskOutcome.Completed),
                    s.Tasks.Count(t => t.Outcome == TestTaskOutcome.Struggled),
                    s.Tasks.Count(t => t.Outcome == TestTaskOutcome.NotCompleted),
                    s.Files.Count,
                    issues.GetValueOrDefault(s.Id))),
            ],
            summary.Coverage));
    }

    private static async Task<IResult> Show(Guid id, Guid auditId, long sessionId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        return audit is not null && await LoadAsync(db, audit, sessionId, cancellationToken) is { } session
            ? Results.Ok(session)
            : Results.NotFound();
    }

    private static async Task<IResult> Create(
        Guid id,
        Guid auditId,
        TestSessionRequest request,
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

        if (!request.TryValidate([], out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.AuditTestSessions.CountAsync(s => s.AuditId == auditId, cancellationToken) >= AuditTestSession.MaxPerAudit)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["date"] = [$"An audit can have at most {AuditTestSession.MaxPerAudit} test sessions."],
            });
        }

        var now = time.GetUtcNow();
        var session = new AuditTestSession
        {
            AuditId = auditId,
            Tester = string.Empty,
            CreatedBy = UserId(context, users),
            CreatedAt = now,
        };
        request.ApplyTo(session, now);
        db.AuditTestSessions.Add(session);
        audit!.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/projects/{id}/audits/{auditId}/user-tests/{session.Id}",
            await LoadAsync(db, audit, session.Id, cancellationToken));
    }

    private static async Task<IResult> Update(
        Guid id, Guid auditId, long sessionId, TestSessionRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var session = await db.AuditTestSessions.Include(s => s.Tasks)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.AuditId == auditId, cancellationToken);
        if (session is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate([.. session.Tasks.Select(t => t.Id)], out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        request.ApplyTo(session, now);
        audit!.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await LoadAsync(db, audit, session.Id, cancellationToken));
    }

    private static async Task<IResult> Delete(
        Guid id, Guid auditId, long sessionId, EqlioDbContext db, EvidenceStore store, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var session = await db.AuditTestSessions.Include(s => s.Files)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.AuditId == auditId, cancellationToken);
        if (session is null)
        {
            return Results.NotFound();
        }

        var files = session.Files.Select(f => f.FilePath).ToList();
        db.AuditTestSessions.Remove(session);
        audit!.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        foreach (var file in files)
        {
            store.Delete(file);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> AddFile(
        Guid id, Guid auditId, long sessionId, HttpRequest request, EqlioDbContext db, EvidenceStore store, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var session = await db.AuditTestSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.AuditId == auditId, cancellationToken);
        if (session is null)
        {
            return Results.NotFound();
        }

        if (!request.HasFormContentType)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["Send the file as multipart/form-data."] });
        }

        var form = await request.ReadFormAsync(cancellationToken);
        var file = form.Files.GetFile("file");
        string? error = null;
        byte[] content = [];
        (string ContentType, string Extension)? type = null;
        if (file is null || file.Length == 0)
        {
            error = "Choose an image file.";
        }
        else if (file.Length > EvidenceFile.MaxBytes)
        {
            error = "The file is larger than 10 MB.";
        }
        else
        {
            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer, cancellationToken);
            content = buffer.ToArray();
            type = EvidenceFile.Detect(content);
            if (type is null)
            {
                error = "Use a PNG, JPEG or WebP image.";
            }
        }

        if (error is null && await db.AuditTestFiles.CountAsync(f => f.SessionId == sessionId, cancellationToken) >= AuditTestFile.MaxPerSession)
        {
            error = $"A session can have at most {AuditTestFile.MaxPerSession} files.";
        }

        if (error is not null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [error] });
        }

        var now = time.GetUtcNow();
        var stored = new AuditTestFile
        {
            SessionId = sessionId,
            Name = EvidenceFile.SafeName(file!.FileName),
            FilePath = await store.WriteAsync(EvidenceStore.AuditPathFor(auditId, Guid.CreateVersion7(), type!.Value.Extension), content, cancellationToken),
            ContentType = type.Value.ContentType,
            FileSize = content.Length,
            CreatedAt = now,
        };
        db.AuditTestFiles.Add(stored);
        session.UpdatedAt = now;
        audit!.UpdatedAt = now;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            store.Delete(stored.FilePath);
            throw;
        }

        return Results.Created(
            $"/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}/files/{stored.Id}",
            await LoadAsync(db, audit, sessionId, cancellationToken));
    }

    private static async Task<IResult> FileDownload(
        Guid id, Guid auditId, long sessionId, long fileId, EqlioDbContext db, EvidenceStore store, HttpContext context, CancellationToken cancellationToken)
    {
        var file = await db.AuditTestFiles.AsNoTracking()
            .Where(f => f.Id == fileId && f.SessionId == sessionId &&
                        db.AuditTestSessions.Any(s => s.Id == sessionId && s.AuditId == auditId &&
                                                      db.Audits.Any(a => a.Id == auditId && a.ProjectId == id)))
            .Select(f => new { f.FilePath, f.ContentType })
            .FirstOrDefaultAsync(cancellationToken);
        if (store.Resolve(file?.FilePath) is not { } full || !File.Exists(full))
        {
            return Results.NotFound();
        }

        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        return Results.File(full, file!.ContentType);
    }

    private static async Task<IResult> DeleteFile(
        Guid id, Guid auditId, long sessionId, long fileId, EqlioDbContext db, EvidenceStore store, TimeProvider time, CancellationToken cancellationToken)
    {
        var (audit, problem) = await FindAsync(id, auditId, db, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        var file = await db.AuditTestFiles
            .FirstOrDefaultAsync(f => f.Id == fileId && f.SessionId == sessionId && db.AuditTestSessions.Any(s => s.Id == sessionId && s.AuditId == auditId), cancellationToken);
        if (file is null)
        {
            return Results.NotFound();
        }

        db.AuditTestFiles.Remove(file);
        audit!.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        store.Delete(file.FilePath);
        return Results.Ok(await LoadAsync(db, audit, sessionId, cancellationToken));
    }

    private static async Task<IResult> CreateIssue(
        Guid id,
        Guid auditId,
        long sessionId,
        TestIssueRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        // Like issues from failed criteria, issues can still be recorded once the audit is locked.
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var session = await db.AuditTestSessions.AsNoTracking().Include(s => s.Tasks)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.AuditId == auditId, cancellationToken);
        if (session is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var found = string.IsNullOrWhiteSpace(request.Criterion) ? null : AuditCriteria.Find(audit!, request.Criterion.Trim());
        if (found is null)
        {
            errors["criterion"] = ["Choose a success criterion of the audit."];
        }

        var title = request.Title?.Trim() ?? string.Empty;
        if (title.Length is 0 or > Issue.TitleMaxLength)
        {
            errors["title"] = [$"Enter a description of at most {Issue.TitleMaxLength} characters."];
        }

        var impact = request.Impact ?? "serious";
        if (!IssueQuery.ImpactOrder.Contains(impact))
        {
            errors["impact"] = ["Choose critical, serious, moderate or minor."];
        }

        if (request.TaskId is { } taskId && session.Tasks.All(t => t.Id != taskId))
        {
            errors["taskId"] = ["Choose a task of this session."];
        }

        string? pageUrl = null;
        if (!string.IsNullOrWhiteSpace(request.PageUrl))
        {
            if (ScanUrl.TryNormalize(request.PageUrl, out var url))
            {
                pageUrl = url;
            }
            else
            {
                errors["pageUrl"] = ["Enter a full http or https address."];
            }
        }

        var selector = string.IsNullOrWhiteSpace(request.Selector) ? null : request.Selector.Trim();
        if (selector?.Length > Issue.SelectorMaxLength)
        {
            errors["selector"] = [$"Use at most {Issue.SelectorMaxLength} characters."];
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > Issue.NoteMaxLength)
        {
            errors["note"] = [$"Use at most {Issue.NoteMaxLength} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        var criterion = AuditCriteria.Wcag(audit!, found!.Number);
        var issue = new Issue
        {
            ProjectId = id,
            Fingerprint = $"manual-{Guid.CreateVersion7():N}",
            Signature = $"usertest|{sessionId}|{request.TaskId}|{criterion}|{pageUrl}|{selector}|{title}",
            Kind = ScanIssueKind.Violation,
            RuleId = Issue.ManualRuleId,
            Source = IssueSource.Manual,
            AuditId = auditId,
            TestSessionId = sessionId,
            TestTaskId = request.TaskId,
            Criterion = criterion,
            Title = title,
            PageUrl = pageUrl,
            Selector = selector,
            Impact = impact,
            Note = note,
            FirstSeenAt = now,
            LastSeenAt = now,
            StatusChangedAt = note is null ? null : now,
        };
        if (issue.Signature.Length > Issue.SignatureMaxLength)
        {
            issue.Signature = issue.Signature[..Issue.SignatureMaxLength];
        }

        db.Issues.Add(issue);
        await db.SaveChangesAsync(cancellationToken);
        if (note is not null)
        {
            db.IssueStatusChanges.Add(new IssueStatusChange
            {
                IssueId = issue.Id,
                FromStatus = IssueStatus.Open,
                ToStatus = IssueStatus.Open,
                NoteChanged = true,
                Note = note,
                Cause = IssueStatusCause.Manual,
                UserId = UserId(context, users),
                ChangedAt = now,
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Created($"/api/issues/{issue.Id}", await LoadAsync(db, audit!, sessionId, cancellationToken));
    }

    /// <summary>The audit, and the answer to give when it cannot change because it is locked.</summary>
    private static async Task<(Audit? Audit, IResult? Problem)> FindAsync(
        Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return (null, Results.NotFound());
        }

        return audit.Locked ? (audit, AuditChecklistEndpoints.LockedProblem()) : (audit, null);
    }

    private static async Task<TestSessionDto?> LoadAsync(EqlioDbContext db, Audit audit, long sessionId, CancellationToken cancellationToken)
    {
        var session = await db.AuditTestSessions.AsNoTracking()
            .Include(s => s.Tasks)
            .Include(s => s.Files)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.AuditId == audit.Id, cancellationToken);
        if (session is null)
        {
            return null;
        }

        var issues = await db.Issues.AsNoTracking()
            .Where(i => i.TestSessionId == sessionId)
            .OrderBy(i => i.Id)
            .Select(i => new TestIssueDto(i.Id, i.TestTaskId, i.Criterion ?? string.Empty, i.Title ?? string.Empty, i.Impact ?? "serious", i.Status))
            .ToListAsync(cancellationToken);
        var createdBy = session.CreatedBy is { } user
            ? await db.Users.AsNoTracking().Where(u => u.Id == user).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken)
            : null;
        return new TestSessionDto(
            session.Id,
            audit.Locked,
            session.Date,
            session.Tester,
            session.Participant,
            session.Consent ? session.DisabilityCategory : null,
            session.Consent,
            session.AssistiveTechnology,
            session.AssistiveTechnologyName,
            session.AssistiveTechnologyVersion,
            session.Browser,
            session.OperatingSystem,
            session.Device,
            session.Observations,
            [.. session.Tasks.OrderBy(t => t.Position).Select(t => new TestTaskDto(t.Id, t.Title, t.Outcome, t.Observation))],
            [.. session.Files.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id).Select(f => new TestFileDto(f.Id, f.Name, f.ContentType, f.FileSize, f.CreatedAt))],
            issues,
            createdBy,
            session.CreatedAt,
            session.UpdatedAt);
    }

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;
}

/// <param name="Id">A stored task's id to keep it (and the issues that name it); left out for a new task.</param>
/// <param name="Outcome"><c>completed</c>, <c>struggled</c> or <c>notCompleted</c>; left out while not tried.</param>
public record TestTaskRequest(long? Id, string? Title, TestTaskOutcome? Outcome, string? Observation);

/// <param name="Tester">A pseudonym or role, such as "Tester A"; a real name is not needed.</param>
/// <param name="Participant">True for a participant with a disability, false for an expert using assistive technology.</param>
/// <param name="DisabilityCategory">
/// A participant's general category (<c>vision</c>, <c>hearing</c>, <c>mobility</c>, <c>cognitive</c>, <c>speech</c>,
/// <c>multiple</c>); accepted only together with <c>consent: true</c>. Health data; leave it out when not needed.
/// </param>
/// <param name="Consent">Whether the participant gave explicit consent to recording the category.</param>
/// <param name="AssistiveTechnology"><c>none</c>, <c>screenReader</c>, <c>magnifier</c>, <c>voiceControl</c>, <c>switchAccess</c> or <c>other</c>.</param>
/// <param name="Tasks">The tasks tried, in order; they replace the stored ones (at most 30).</param>
public record TestSessionRequest(
    DateOnly? Date,
    string? Tester,
    bool? Participant,
    DisabilityCategory? DisabilityCategory,
    bool? Consent,
    AssistiveTechnologyKind? AssistiveTechnology,
    string? AssistiveTechnologyName,
    string? AssistiveTechnologyVersion,
    string? Browser,
    string? OperatingSystem,
    string? Device,
    string? Observations,
    IReadOnlyList<TestTaskRequest>? Tasks)
{
    /// <param name="storedTasks">The ids of the session's stored tasks, which the request may name.</param>
    public bool TryValidate(HashSet<long> storedTasks, out Dictionary<string, string[]> errors)
    {
        errors = [];
        if (Date is null)
        {
            errors["date"] = ["Enter the day of the session."];
        }

        var tester = Tester?.Trim() ?? string.Empty;
        if (tester.Length is 0 or > AuditTestSession.TesterMaxLength)
        {
            errors["tester"] = [$"Enter a pseudonym or role of at most {AuditTestSession.TesterMaxLength} characters."];
        }

        if (AssistiveTechnology is not { } kind || !Enum.IsDefined(kind))
        {
            errors["assistiveTechnology"] = ["Choose none, screenReader, magnifier, voiceControl, switchAccess or other."];
        }

        if (DisabilityCategory is { } category)
        {
            if (!Enum.IsDefined(category))
            {
                errors["disabilityCategory"] = ["Choose vision, hearing, mobility, cognitive, speech or multiple."];
            }
            else if (Participant != true)
            {
                errors["disabilityCategory"] = ["A disability category belongs to a participant with a disability only."];
            }
            else if (Consent != true)
            {
                // Health data: never stored without the participant's explicit consent.
                errors["disabilityCategory"] = ["Record the participant's explicit consent before recording a disability category."];
            }
        }

        foreach (var (field, value) in new[]
        {
            ("assistiveTechnologyName", AssistiveTechnologyName),
            ("assistiveTechnologyVersion", AssistiveTechnologyVersion),
            ("browser", Browser),
            ("operatingSystem", OperatingSystem),
            ("device", Device),
        })
        {
            if (value?.Trim().Length > AuditTestSession.TextMaxLength)
            {
                errors[field] = [$"Use at most {AuditTestSession.TextMaxLength} characters."];
            }
        }

        if (Observations?.Trim().Length > AuditTestSession.ObservationsMaxLength)
        {
            errors["observations"] = [$"Use at most {AuditTestSession.ObservationsMaxLength} characters."];
        }

        var tasks = Tasks ?? [];
        if (tasks.Count > AuditTestTask.MaxPerSession)
        {
            errors["tasks"] = [$"Enter at most {AuditTestTask.MaxPerSession} tasks."];
            return false;
        }

        var seen = new HashSet<long>();
        for (var i = 0; i < tasks.Count; i++)
        {
            var task = tasks[i];
            var title = task.Title?.Trim() ?? string.Empty;
            if (title.Length is 0 or > AuditTestTask.TitleMaxLength)
            {
                errors[$"tasks[{i}].title"] = [$"Enter a task of at most {AuditTestTask.TitleMaxLength} characters."];
            }

            if (task.Outcome is { } outcome && !Enum.IsDefined(outcome))
            {
                errors[$"tasks[{i}].outcome"] = ["Choose completed, struggled or notCompleted, or leave it out."];
            }

            if (task.Observation?.Trim().Length > AuditTestTask.ObservationMaxLength)
            {
                errors[$"tasks[{i}].observation"] = [$"Use at most {AuditTestTask.ObservationMaxLength} characters."];
            }

            if (task.Id is { } id && (!storedTasks.Contains(id) || !seen.Add(id)))
            {
                errors[$"tasks[{i}].id"] = ["Name a task of this session once, or leave the id out for a new task."];
            }
        }

        return errors.Count == 0;
    }

    /// <summary>Copies the request to the session; its tasks replace the stored ones, keeping those sent with their id.</summary>
    public void ApplyTo(AuditTestSession session, DateTimeOffset now)
    {
        session.Date = Date!.Value;
        session.Tester = Tester!.Trim();
        session.Participant = Participant ?? false;
        session.Consent = session.Participant && Consent == true;
        session.DisabilityCategory = session.Consent ? DisabilityCategory : null;
        session.AssistiveTechnology = AssistiveTechnology!.Value;
        session.AssistiveTechnologyName = Clean(AssistiveTechnologyName);
        session.AssistiveTechnologyVersion = Clean(AssistiveTechnologyVersion);
        session.Browser = Clean(Browser);
        session.OperatingSystem = Clean(OperatingSystem);
        session.Device = Clean(Device);
        session.Observations = Clean(Observations);
        session.UpdatedAt = now;

        var given = Tasks ?? [];
        var kept = given.Where(t => t.Id is not null).Select(t => t.Id!.Value).ToHashSet();
        session.Tasks.RemoveAll(t => !kept.Contains(t.Id));
        for (var i = 0; i < given.Count; i++)
        {
            var request = given[i];
            var task = request.Id is { } id ? session.Tasks.First(t => t.Id == id) : null;
            if (task is null)
            {
                task = new AuditTestTask { Title = string.Empty };
                session.Tasks.Add(task);
            }

            task.Position = i;
            task.Title = request.Title!.Trim();
            task.Outcome = request.Outcome;
            task.Observation = Clean(request.Observation);
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <param name="TaskId">The session's task the observation was made in, if any.</param>
/// <param name="Criterion">A success criterion of the audit, such as <c>2.1.1</c>.</param>
/// <param name="PageUrl">The page concerned, any http or https address.</param>
/// <param name="Impact">critical, serious (the default), moderate or minor.</param>
public record TestIssueRequest(long? TaskId, string? Criterion, string? Title, string? PageUrl, string? Selector, string? Impact, string? Note);

/// <summary>The form of an evidence file upload.</summary>
/// <param name="File">A PNG, JPEG or WebP image of up to 10 MB.</param>
public record TestFileForm(IFormFile File);

public record TestTaskDto(long Id, string Title, TestTaskOutcome? Outcome, string? Observation);

public record TestFileDto(long Id, string Name, string ContentType, long FileSize, DateTimeOffset CreatedAt);

/// <param name="TaskId">The task the observation was made in; empty when none was named or it was removed.</param>
public record TestIssueDto(long Id, long? TaskId, string Criterion, string Title, string Impact, IssueStatus Status);

/// <param name="Locked">Whether the audit is locked, so the session cannot change.</param>
/// <param name="DisabilityCategory">Only when consent was recorded.</param>
/// <param name="CreatedBy">The e-mail address of who recorded it.</param>
public record TestSessionDto(
    long Id,
    bool Locked,
    DateOnly Date,
    string Tester,
    bool Participant,
    DisabilityCategory? DisabilityCategory,
    bool Consent,
    AssistiveTechnologyKind AssistiveTechnology,
    string? AssistiveTechnologyName,
    string? AssistiveTechnologyVersion,
    string? Browser,
    string? OperatingSystem,
    string? Device,
    string? Observations,
    IReadOnlyList<TestTaskDto> Tasks,
    IReadOnlyList<TestFileDto> Files,
    IReadOnlyList<TestIssueDto> Issues,
    string? CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record TestSessionSummaryDto(
    long Id,
    DateOnly Date,
    string Tester,
    bool Participant,
    AssistiveTechnologyKind AssistiveTechnology,
    string? AssistiveTechnologyName,
    string? AssistiveTechnologyVersion,
    string? Browser,
    string? OperatingSystem,
    string? Device,
    int Tasks,
    int Completed,
    int Struggled,
    int NotCompleted,
    int Files,
    int Issues);

/// <param name="Coverage">Each combination of assistive technology, browser and operating system, with how its tasks went.</param>
public record UserTestListDto(bool Locked, IReadOnlyList<TestSessionSummaryDto> Sessions, IReadOnlyList<UserTestSummary.Combination> Coverage);
