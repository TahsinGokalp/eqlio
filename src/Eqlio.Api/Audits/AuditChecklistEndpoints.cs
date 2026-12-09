using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>
/// The checklist of an audit: a result for every success criterion of its standard, for the whole criterion and page
/// by page, with notes, evidence and the record of who set what; issues recorded from failures; and locking the audit
/// once it is completed.
/// </summary>
public static class AuditChecklistEndpoints
{
    public const int HistoryLimit = 100;
    public const int AutomatedIssueLimit = 50;

    public static void MapAuditChecklistEndpoints(this RouteGroupBuilder api)
    {
        var audit = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}").WithTags("Audits");
        audit.MapGet("/checklist", Checklist)
            .WithSummary("Every success criterion of the audit's standard with its result, page results and what the latest scan found")
            .Produces<ChecklistDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapGet("/criteria/{criterion}", Criterion)
            .WithSummary("One criterion of the audit: its results, page by page, evidence, record of changes, scan findings and recorded issues")
            .Produces<CriterionResultDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapPut("/criteria/{criterion}/result", SetResult)
            .WithSummary("Set the result and note of a criterion, for the whole criterion or one sample page")
            .Produces<CriterionResultDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPost("/criteria/{criterion}/evidence", AddEvidence)
            .WithSummary("Add evidence to a criterion: a screenshot (PNG, JPEG or WebP, up to 10 MB), an address or an element selector")
            .Accepts<EvidenceForm>("multipart/form-data")
            .Produces<CriterionResultDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapGet("/evidence/{evidenceId:long}/file", EvidenceFileDownload)
            .WithSummary("The uploaded screenshot of a piece of evidence")
            .Produces(StatusCodes.Status200OK, contentType: "image/png")
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapDelete("/evidence/{evidenceId:long}", DeleteEvidence)
            .WithSummary("Remove a piece of evidence")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        audit.MapPost("/criteria/{criterion}/issues", CreateIssue)
            .WithSummary("Record an issue of the project from a failed criterion; its source is manual")
            .Produces<ManualIssueDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audit.MapPost("/lock", Lock)
            .WithSummary("Lock the audit as completed: from then on its details, sample, results and evidence cannot change")
            .Produces<AuditDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The answer to a change of a locked audit.</summary>
    internal static IResult LockedProblem() => Results.Problem(
        title: "The audit is locked as completed and cannot be changed.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "locked" });

    private static async Task<IResult> Checklist(Guid id, Guid auditId, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var language = CriterionDto.Language(lang);
        var results = await AuditResults.LoadAsync(db, auditId, null, cancellationToken);
        var automated = await AutomatedFindings.LoadAsync(db, audit, cancellationToken);
        var evidence = await db.AuditEvidence.AsNoTracking()
            .Where(e => e.AuditId == auditId)
            .GroupBy(e => e.Criterion)
            .Select(g => new { Criterion = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Criterion, g => g.Count, cancellationToken);
        var users = await UserNamesAsync(db, cancellationToken);

        var items = AuditCriteria.For(audit)
            .Select(c =>
            {
                var counts = automated.For(AuditCriteria.Wcag(audit, c.Number));
                var overall = results.Overall(c.Number);
                var latest = results.Latest(c.Number);
                var pageOutcomes = results.Pages.Select(url => results.OnPage(c.Number, url)?.Outcome ?? AuditOutcome.NotChecked).ToList();
                return new ChecklistItemDto(
                    c.Number,
                    c.Name(language),
                    c.Level,
                    c.Version,
                    c.Automation,
                    c.UnderstandingUrl,
                    overall,
                    results.Own(c.Number)?.Outcome ?? AuditOutcome.NotChecked,
                    Suggested(overall, counts),
                    pageOutcomes.Count(o => o != AuditOutcome.NotChecked),
                    pageOutcomes.Count(o => o == AuditOutcome.Fail),
                    new AutomatedCountDto(counts.Violations, counts.NeedsReview),
                    evidence.GetValueOrDefault(c.Number),
                    latest is null ? null : Name(users, latest.UpdatedBy),
                    latest?.UpdatedAt,
                    AuditCriteria.Clause(audit, c.Number),
                    AuditCriteria.Step(audit, c.Number));
            })
            .ToList();

        return Results.Ok(new ChecklistDto(
            audit.Id,
            audit.WcagVersion,
            audit.WcagLevel,
            audit.LockedAt,
            audit.LockedBy is { } by ? Name(users, by) : null,
            automated.ScanId,
            automated.ScanDate,
            results.Pages.Count,
            items.Count,
            items.Count(i => i.Outcome != AuditOutcome.NotChecked),
            items,
            audit.Standard,
            AuditCriteria.Version(audit)?.Version));
    }

    private static async Task<IResult> Criterion(
        Guid id, Guid auditId, string criterion, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || InAudit(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        return Results.Ok(await LoadCriterionAsync(db, audit, found, CriterionDto.Language(lang), cancellationToken));
    }

    private static async Task<IResult> SetResult(
        Guid id,
        Guid auditId,
        string criterion,
        string? lang,
        AuditResultRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || InAudit(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return LockedProblem();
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

        var stored = await db.AuditResults.FirstOrDefaultAsync(
            r => r.AuditId == auditId && r.Criterion == found.Number && r.PageUrl == pageUrl, cancellationToken);
        if (request.Version is { } version && version != (stored?.Version ?? 0))
        {
            var names = await UserNamesAsync(db, cancellationToken);
            return AuditWorkspaceEndpoints.ConflictProblem(new ResultDto(
                stored?.Outcome ?? AuditOutcome.NotChecked, stored?.Note, Name(names, stored?.UpdatedBy), stored?.UpdatedAt, stored?.Version ?? 0));
        }

        var noteChanged = (stored?.Note ?? null) != note;
        if (stored?.Outcome != outcome || noteChanged)
        {
            var now = time.GetUtcNow();
            var userId = UserId(context, users);
            if (stored is null)
            {
                stored = new AuditResult { AuditId = auditId, Criterion = found.Number, PageUrl = pageUrl };
                db.AuditResults.Add(stored);
            }

            stored.Outcome = outcome;
            stored.Note = note;
            stored.Version++;
            stored.UpdatedBy = userId;
            stored.UpdatedAt = now;
            db.AuditResultChanges.Add(new AuditResultChange
            {
                AuditId = auditId,
                Criterion = found.Number,
                PageUrl = pageUrl,
                Outcome = outcome,
                NoteChanged = noteChanged,
                UserId = userId,
                ChangedAt = now,
            });
            audit.UpdatedAt = now;
            await AuditWorkspaceEndpoints.ResultsChangedAsync(db, auditId, found.Number, cancellationToken);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (AuditWorkspaceEndpoints.IsRace(exception))
            {
                // Someone saved the same result at the same moment; answer with theirs.
                db.ChangeTracker.Clear();
                var theirs = await db.AuditResults.AsNoTracking().FirstOrDefaultAsync(
                    r => r.AuditId == auditId && r.Criterion == found.Number && r.PageUrl == pageUrl, cancellationToken);
                var names = await UserNamesAsync(db, cancellationToken);
                return AuditWorkspaceEndpoints.ConflictProblem(new ResultDto(
                    theirs?.Outcome ?? AuditOutcome.NotChecked, theirs?.Note, Name(names, theirs?.UpdatedBy), theirs?.UpdatedAt, theirs?.Version ?? 0));
            }
        }

        return Results.Ok(await LoadCriterionAsync(db, audit, found, CriterionDto.Language(lang), cancellationToken));
    }

    private static async Task<IResult> AddEvidence(
        Guid id,
        Guid auditId,
        string criterion,
        string? lang,
        HttpRequest request,
        EqlioDbContext db,
        EvidenceStore store,
        UserManager<EqlioUser> users,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || InAudit(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return LockedProblem();
        }

        if (!request.HasFormContentType)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["kind"] = ["Send the evidence as multipart/form-data."] });
        }

        var form = await request.ReadFormAsync(cancellationToken);
        var errors = new Dictionary<string, string[]>();
        var kind = form["kind"].ToString() switch
        {
            "screenshot" => AuditEvidenceKind.Screenshot,
            "url" => AuditEvidenceKind.Url,
            "selector" => AuditEvidenceKind.Selector,
            _ => (AuditEvidenceKind?)null,
        };
        if (kind is null)
        {
            errors["kind"] = ["Choose screenshot, url or selector."];
        }

        var note = form["note"].ToString().Trim() is { Length: > 0 } text ? text : null;
        if (note?.Length > AuditEvidence.NoteMaxLength)
        {
            errors["note"] = [$"Use at most {AuditEvidence.NoteMaxLength} characters."];
        }

        var pageUrl = await SamplePageAsync(db, auditId, form["pageUrl"].ToString(), errors, cancellationToken);
        var step = form["step"].ToString().Trim() is { Length: > 0 } stepId ? stepId : null;
        if (step is not null && !AuditStepCatalog.Current.For(AuditCriteria.Wcag(audit, found.Number)).Any(s => s.Id == step))
        {
            errors["step"] = ["Choose a test step of the criterion."];
        }

        string value = string.Empty;
        byte[]? content = null;
        (string ContentType, string Extension)? type = null;
        if (kind == AuditEvidenceKind.Screenshot)
        {
            var file = form.Files.GetFile("file");
            if (file is null || file.Length == 0)
            {
                errors["file"] = ["Choose an image file."];
            }
            else if (file.Length > EvidenceFile.MaxBytes)
            {
                errors["file"] = ["The file is larger than 10 MB."];
            }
            else
            {
                using var buffer = new MemoryStream((int)file.Length);
                await file.CopyToAsync(buffer, cancellationToken);
                content = buffer.ToArray();
                type = EvidenceFile.Detect(content);
                if (type is null)
                {
                    errors["file"] = ["Use a PNG, JPEG or WebP image."];
                }

                value = EvidenceFile.SafeName(file.FileName);
            }
        }
        else if (kind == AuditEvidenceKind.Url)
        {
            if (!ScanUrl.TryNormalize(form["value"].ToString(), out var url))
            {
                errors["value"] = ["Enter a full http or https address."];
            }

            value = url;
        }
        else if (kind == AuditEvidenceKind.Selector)
        {
            value = form["value"].ToString().Trim();
            if (value.Length is 0 or > AuditEvidence.ValueMaxLength)
            {
                errors["value"] = [$"Enter a selector of at most {AuditEvidence.ValueMaxLength} characters."];
            }
        }

        if (errors.Count == 0 &&
            await db.AuditEvidence.CountAsync(e => e.AuditId == auditId && e.Criterion == found.Number && e.PageUrl == pageUrl, cancellationToken)
                >= AuditEvidence.MaxPerResult)
        {
            errors["kind"] = [$"A result can have at most {AuditEvidence.MaxPerResult} pieces of evidence."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        var evidence = new AuditEvidence
        {
            AuditId = auditId,
            Criterion = found.Number,
            PageUrl = pageUrl,
            Step = step,
            Kind = kind!.Value,
            Value = value,
            Note = note,
            CreatedBy = UserId(request.HttpContext, users),
            CreatedAt = now,
        };
        if (content is not null && type is { } image)
        {
            evidence.FilePath = await store.WriteAsync(
                EvidenceStore.AuditPathFor(auditId, Guid.CreateVersion7(), image.Extension), content, cancellationToken);
            evidence.ContentType = image.ContentType;
            evidence.FileSize = content.Length;
        }

        db.AuditEvidence.Add(evidence);
        audit.UpdatedAt = now;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            store.Delete(evidence.FilePath);
            throw;
        }

        return Results.Created(
            $"/api/projects/{id}/audits/{auditId}/criteria/{found.Number}",
            await LoadCriterionAsync(db, audit, found, CriterionDto.Language(lang), cancellationToken));
    }

    private static async Task<IResult> EvidenceFileDownload(
        Guid id, Guid auditId, long evidenceId, EqlioDbContext db, EvidenceStore store, HttpContext context, CancellationToken cancellationToken)
    {
        var file = await db.AuditEvidence.AsNoTracking()
            .Where(e => e.Id == evidenceId && e.AuditId == auditId && db.Audits.Any(a => a.Id == auditId && a.ProjectId == id))
            .Select(e => new { e.FilePath, e.ContentType, e.Value })
            .FirstOrDefaultAsync(cancellationToken);
        if (store.Resolve(file?.FilePath) is not { } full || !File.Exists(full))
        {
            return Results.NotFound();
        }

        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        return Results.File(full, file!.ContentType ?? "application/octet-stream");
    }

    private static async Task<IResult> DeleteEvidence(
        Guid id, Guid auditId, long evidenceId, EqlioDbContext db, EvidenceStore store, TimeProvider time, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        var evidence = audit is null
            ? null
            : await db.AuditEvidence.FirstOrDefaultAsync(e => e.Id == evidenceId && e.AuditId == auditId, cancellationToken);
        if (audit is null || evidence is null)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return LockedProblem();
        }

        db.AuditEvidence.Remove(evidence);
        audit.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        store.Delete(evidence.FilePath);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateIssue(
        Guid id,
        Guid auditId,
        string criterion,
        ManualIssueRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || InAudit(audit, criterion) is not { } found)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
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

        var pageUrl = await SamplePageAsync(db, auditId, request.PageUrl, errors, cancellationToken);
        if (errors.Count == 0)
        {
            var results = await AuditResults.LoadAsync(db, auditId, found.Number, cancellationToken);
            var failed = pageUrl is null
                ? results.Overall(found.Number) == AuditOutcome.Fail
                : results.OnPage(found.Number, pageUrl)?.Outcome == AuditOutcome.Fail || results.Own(found.Number)?.Outcome == AuditOutcome.Fail;
            if (!failed)
            {
                errors["outcome"] = [pageUrl is null
                    ? "Only a failed criterion can be recorded as an issue."
                    : "Only a criterion that failed on this page, or as a whole, can be recorded as an issue of the page."];
            }
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        var issueKey = Guid.CreateVersion7();
        var issue = new Issue
        {
            ProjectId = id,
            Fingerprint = $"manual-{issueKey:N}",
            Signature = $"manual|{found.Number}|{pageUrl}|{selector}|{title}",
            Kind = ScanIssueKind.Violation,
            RuleId = Issue.ManualRuleId,
            Source = IssueSource.Manual,
            AuditId = auditId,
            Criterion = AuditCriteria.Wcag(audit, found.Number),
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

        return Results.Created($"/api/issues/{issue.Id}", new ManualIssueDto(issue.Id, found.Number, title, pageUrl, selector, impact, issue.Status));
    }

    private static async Task<IResult> Lock(
        Guid id, Guid auditId, EqlioDbContext db, UserManager<EqlioUser> users, HttpContext context, TimeProvider time, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        if (!audit.Locked && await AuditWorkspaceEndpoints.PendingReviewsAsync(db, audit, cancellationToken) is > 0 and var pending)
        {
            return AuditWorkspaceEndpoints.ReviewPendingProblem(pending);
        }

        if (!audit.Locked)
        {
            LockNow(audit, UserId(context, users), time.GetUtcNow());
            db.Record(context, SecurityEventKind.AuditLocked, audit.Name, projectId: id, recordType: "audit", recordId: audit.Id.ToString());
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(await AuditDto.LoadAsync(db, audit.Id, cancellationToken));
    }

    /// <summary>Locks the audit as completed; the sample is frozen too, if it was not yet.</summary>
    internal static void LockNow(Audit audit, Guid? userId, DateTimeOffset now)
    {
        audit.Status = AuditStatus.Completed;
        audit.LockedAt = now;
        audit.LockedBy = userId;
        if (!audit.SampleFrozen)
        {
            audit.SampleFrozenAt = now;
            audit.SampleFrozenBy = userId;
        }

        audit.UpdatedAt = now;
    }

    private static async Task<CriterionResultDto> LoadCriterionAsync(
        EqlioDbContext db, Audit audit, WcagCriterion criterion, string language, CancellationToken cancellationToken)
    {
        var results = await AuditResults.LoadAsync(db, audit.Id, criterion.Number, cancellationToken);
        var automated = await AutomatedFindings.LoadAsync(db, audit, cancellationToken);
        var counts = automated.For(AuditCriteria.Wcag(audit, criterion.Number));
        var users = await UserNamesAsync(db, cancellationToken);
        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == audit.Id)
            .OrderBy(p => p.Position)
            .Select(p => new { p.Url, p.Title, p.PageType })
            .ToListAsync(cancellationToken);
        var evidence = await db.AuditEvidence.AsNoTracking()
            .Where(e => e.AuditId == audit.Id && e.Criterion == criterion.Number)
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
        var history = await db.AuditResultChanges.AsNoTracking()
            .Where(c => c.AuditId == audit.Id && c.Criterion == criterion.Number)
            .OrderByDescending(c => c.ChangedAt)
            .ThenByDescending(c => c.Id)
            .Take(HistoryLimit)
            .ToListAsync(cancellationToken);
        // An issue recorded from a test step that is part of a criterion carries the whole criterion.
        var issueCriterion = AuditCriteria.Wcag(audit, criterion.Number);
        var issues = await db.Issues.AsNoTracking()
            .Where(i => i.AuditId == audit.Id && i.Source == IssueSource.Manual && i.Criterion == issueCriterion)
            .OrderBy(i => i.Id)
            .Select(i => new ManualIssueDto(i.Id, i.Criterion!, i.Title ?? string.Empty, i.PageUrl, i.Selector, i.Impact ?? "serious", i.Status))
            .ToListAsync(cancellationToken);

        ResultDto Result(AuditResult? result) => new(
            result?.Outcome ?? AuditOutcome.NotChecked,
            result?.Note,
            result is null ? null : Name(users, result.UpdatedBy),
            result?.UpdatedAt,
            result?.Version ?? 0);

        var overall = results.Overall(criterion.Number);
        return new CriterionResultDto(
            criterion.Number,
            criterion.Name(language),
            criterion.Level,
            criterion.Version,
            criterion.Automation,
            criterion.UnderstandingUrl,
            audit.Locked,
            overall,
            Suggested(overall, counts),
            Result(results.Own(criterion.Number)),
            [
                .. pages.Select(p => new PageResultDto(
                    p.Url, p.Title, p.PageType, Result(results.OnPage(criterion.Number, p.Url)), counts.OnPage(p.Url))),
            ],
            new AutomatedDto(automated.ScanId, automated.ScanDate, counts.Violations, counts.NeedsReview, [.. counts.Issues.Take(AutomatedIssueLimit)]),
            [
                .. evidence.Select(e => new EvidenceDto(
                    e.Id, e.Kind, e.PageUrl, e.Value, e.Note, e.ContentType, e.FileSize, Name(users, e.CreatedBy), e.CreatedAt, e.Step)),
            ],
            [.. history.Select(c => new ResultChangeDto(c.PageUrl, c.Outcome, c.NoteChanged, Name(users, c.UserId), c.ChangedAt))],
            issues,
            AuditCriteria.Clause(audit, criterion.Number),
            AuditCriteria.Step(audit, criterion.Number));
    }

    /// <summary>A failure is suggested while nobody has given a result and the scan found the criterion failing.</summary>
    private static AuditOutcome? Suggested(AuditOutcome overall, AutomatedFindings.Counts counts) =>
        overall == AuditOutcome.NotChecked && counts.Violations > 0 ? AuditOutcome.Fail : null;

    /// <summary>The criterion with this number if the audit's standard includes it.</summary>
    private static WcagCriterion? InAudit(Audit audit, string number) => AuditCriteria.Find(audit, number);

    /// <summary>The sample page a request names (an empty address is the whole criterion); an error if it is not in the sample.</summary>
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

    private static async Task<Dictionary<Guid, string>> UserNamesAsync(EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Email != null)
            .Select(u => new { u.Id, u.Email })
            .ToDictionaryAsync(u => u.Id, u => u.Email!, cancellationToken);

    private static string? Name(Dictionary<Guid, string> users, Guid? id) => id is { } key ? users.GetValueOrDefault(key) : null;

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;
}

/// <param name="PageUrl">A page of the sample; left out or empty, the result of the whole criterion.</param>
/// <param name="Outcome">notChecked, pass, fail or notApplicable.</param>
/// <param name="Note">Replaces the stored note; empty removes it.</param>
/// <param name="Version">
/// The version the change was made from (0 for a result not yet given). When it is not the stored one, nothing is saved
/// and the answer is <c>409</c> with the code <c>conflict</c> and the stored result as <c>current</c>. Left out, the
/// change is saved anyway.
/// </param>
public record AuditResultRequest(string? PageUrl, AuditOutcome? Outcome, string? Note, int? Version = null);

/// <summary>The fields of an evidence upload.</summary>
/// <param name="Kind">screenshot, url or selector.</param>
/// <param name="Value">The address or the selector; not used for a screenshot.</param>
/// <param name="File">The image of a screenshot: PNG, JPEG or WebP, up to 10 MB.</param>
/// <param name="PageUrl">A page of the sample; left out, evidence for the whole criterion.</param>
/// <param name="Step">A test step of the criterion the evidence belongs to; left out, evidence of the result.</param>
public record EvidenceForm(string Kind, string? Value, IFormFile? File, string? PageUrl, string? Note, string? Step = null);

/// <param name="Title">A short description of the problem.</param>
/// <param name="PageUrl">A page of the sample the issue is on; the criterion must have failed on it or as a whole.</param>
/// <param name="Impact">critical, serious (the default), moderate or minor.</param>
public record ManualIssueRequest(string? Title, string? PageUrl, string? Selector, string? Impact, string? Note);

public record ManualIssueDto(long Id, string Criterion, string Title, string? PageUrl, string? Selector, string Impact, IssueStatus Status);

/// <param name="LockedBy">The e-mail address of who locked the audit.</param>
/// <param name="ScanId">The scan whose findings are shown next to each criterion: the sample's, or the latest.</param>
/// <param name="PageCount">Pages in the sample.</param>
/// <param name="Total">Criteria of the audit's standard.</param>
/// <param name="Checked">Criteria with an overall result other than notChecked.</param>
public record ChecklistDto(
    Guid AuditId,
    string WcagVersion,
    string WcagLevel,
    DateTimeOffset? LockedAt,
    string? LockedBy,
    Guid? ScanId,
    DateTimeOffset? ScanCreatedAt,
    int PageCount,
    int Total,
    int Checked,
    IReadOnlyList<ChecklistItemDto> Criteria,
    AuditStandard Standard = AuditStandard.Wcag,
    string? StandardVersion = null);

/// <param name="Outcome">The overall result: a failure on any page or for the whole criterion fails it.</param>
/// <param name="Own">The result given for the whole criterion.</param>
/// <param name="Suggested">fail while no result is given and the scan found failures for the criterion; the decision stays with a person.</param>
/// <param name="PagesChecked">Sample pages with a result.</param>
/// <param name="PagesFailed">Sample pages the criterion failed on.</param>
/// <param name="UpdatedBy">Who changed one of its results last.</param>
/// <param name="Clause">
/// For an audit against EN 301 549, the clause the item stands for; an item of a clause checked by hand has the clause
/// as its number and an empty level.
/// </param>
/// <param name="Step">For an audit under BITV 2.0, the test step the item stands for, such as <c>9.1.1.1a</c>.</param>
public record ChecklistItemDto(
    string Number,
    string Name,
    string Level,
    string Version,
    WcagAutomation Automation,
    string? UnderstandingUrl,
    AuditOutcome Outcome,
    AuditOutcome Own,
    AuditOutcome? Suggested,
    int PagesChecked,
    int PagesFailed,
    AutomatedCountDto Automated,
    int EvidenceCount,
    string? UpdatedBy,
    DateTimeOffset? UpdatedAt,
    string? Clause = null,
    string? Step = null);

/// <param name="UpdatedBy">The e-mail address of who set it last.</param>
/// <param name="Version">Rises with every change; send it back with the next change.</param>
public record ResultDto(AuditOutcome Outcome, string? Note, string? UpdatedBy, DateTimeOffset? UpdatedAt, int Version = 0);

public record PageResultDto(string Url, string? Title, SamplePageType PageType, ResultDto Result, AutomatedCountDto Automated);

/// <param name="Issues">Up to 50 issues of the scan for the criterion, failures first.</param>
public record AutomatedDto(Guid? ScanId, DateTimeOffset? ScanCreatedAt, int Violations, int NeedsReview, IReadOnlyList<AutomatedIssueDto> Issues);

/// <param name="Value">The address, the selector, or a screenshot's file name.</param>
/// <param name="ContentType">A screenshot's image type; its file is at <c>…/evidence/{id}/file</c>.</param>
public record EvidenceDto(
    long Id,
    AuditEvidenceKind Kind,
    string? PageUrl,
    string Value,
    string? Note,
    string? ContentType,
    long? FileSize,
    string? CreatedBy,
    DateTimeOffset CreatedAt,
    string? Step = null);

/// <param name="PageUrl">The page whose result changed; empty for the whole criterion.</param>
/// <param name="Outcome">The result after the change.</param>
public record ResultChangeDto(string? PageUrl, AuditOutcome Outcome, bool NoteChanged, string? User, DateTimeOffset ChangedAt);

/// <param name="Suggested">fail while no result is given and the scan found failures; a person decides.</param>
/// <param name="History">The most recent changes of its results, newest first (at most 100).</param>
/// <param name="Issues">
/// The issues recorded from it in this audit; for a test step that is part of a criterion, those of the whole criterion.
/// </param>
/// <param name="Step">For an audit under BITV 2.0, the test step it stands for.</param>
public record CriterionResultDto(
    string Number,
    string Name,
    string Level,
    string Version,
    WcagAutomation Automation,
    string? UnderstandingUrl,
    bool Locked,
    AuditOutcome Outcome,
    AuditOutcome? Suggested,
    ResultDto Own,
    IReadOnlyList<PageResultDto> Pages,
    AutomatedDto Automated,
    IReadOnlyList<EvidenceDto> Evidence,
    IReadOnlyList<ResultChangeDto> History,
    IReadOnlyList<ManualIssueDto> Issues,
    string? Clause = null,
    string? Step = null);
