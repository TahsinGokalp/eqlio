using System.Security.Cryptography;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Audits.Europe;
using Eqlio.Core.Audits.France;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>A project's manual audits and the sample of pages each one is done on.</summary>
public static class AuditEndpoints
{
    public const int ChangeListLimit = 200;

    public static void MapAuditEndpoints(this RouteGroupBuilder api)
    {
        var audits = api.MapGroup("/projects/{id:guid}/audits").WithTags("Audits");
        audits.MapGet("", ListAudits)
            .WithSummary("The project's audits, newest first")
            .Produces<IReadOnlyList<AuditSummaryDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapPost("", CreateAudit)
            .WithSummary("Start an audit: name, date, WCAG version and level, auditor; it starts as a draft with an empty sample")
            .Produces<AuditDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapGet("/{auditId:guid}", GetAudit)
            .WithSummary("An audit with its sample pages and the changes made to the sample after it was frozen")
            .Produces<AuditDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapPut("/{auditId:guid}", UpdateAudit)
            .WithSummary("Replace an audit's name, date, standard, auditor and status; moving it out of draft freezes the sample")
            .Produces<AuditDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapDelete("/{auditId:guid}", DeleteAudit).RequireRole(UserRole.Admin)
            .WithSummary("Remove an audit with its sample")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapPost("/{auditId:guid}/sample/suggestion", SuggestSample)
            .WithSummary("Suggest a sample from the project's latest scan, or a given one: key page types and random pages; nothing is saved")
            .Produces<SampleSuggestionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapPut("/{auditId:guid}/sample", SaveSample)
            .WithSummary("Replace the audit's sample pages; once the sample is frozen every change is recorded")
            .Produces<AuditDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        audits.MapPost("/{auditId:guid}/sample/freeze", FreezeSample)
            .WithSummary("Freeze the sample: it can still be changed, but every change is recorded with who made it and when")
            .Produces<AuditDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> ListAudits(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var audits = await db.Audits.AsNoTracking()
            .Where(a => a.ProjectId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AuditSummaryDto(
                a.Id,
                a.Name,
                a.Date,
                a.WcagVersion,
                a.WcagLevel,
                a.Auditor,
                a.Status,
                a.Standard,
                a.ChecklistVersion,
                a.Platform,
                a.SamplePages.Count,
                a.SampleFrozenAt,
                a.LockedAt,
                a.UpdatedAt,
                a.Round,
                a.PreviousAuditId))
            .ToListAsync(cancellationToken);
        return Results.Ok(audits);
    }

    private static async Task<IResult> CreateAudit(
        Guid id, AuditRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        AuditTemplate? template = null;
        if (request.TemplateId is { } templateId)
        {
            template = await db.AuditTemplates.AsNoTracking().FirstOrDefaultAsync(t => t.Id == templateId, cancellationToken);
            if (template is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["templateId"] = ["Choose an existing template."] });
            }

            // What the request names wins over the template.
            request = request with
            {
                Standard = request.Standard ?? template.Standard,
                WcagVersion = string.IsNullOrWhiteSpace(request.WcagVersion) ? template.WcagVersion : request.WcagVersion,
                WcagLevel = string.IsNullOrWhiteSpace(request.WcagLevel) ? template.WcagLevel : request.WcagLevel,
                ChecklistVersion = string.IsNullOrWhiteSpace(request.ChecklistVersion) ? template.ChecklistVersion : request.ChecklistVersion,
                Platform = request.Platform ?? template.Platform,
                RequireSecondReview = request.RequireSecondReview ?? template.RequireSecondReview,
            };
        }

        var now = time.GetUtcNow();
        if (!request.TryValidate(project.Settings.WcagVersion, project.Settings.WcagLevel, DateOnly.FromDateTime(now.UtcDateTime), null, out var valid, out var errors, null))
        {
            return Results.ValidationProblem(errors);
        }

        var audit = new Audit
        {
            Id = Guid.CreateVersion7(),
            ProjectId = id,
            Name = valid.Name,
            Date = valid.Date,
            WcagVersion = valid.WcagVersion,
            WcagLevel = valid.WcagLevel,
            Auditor = valid.Auditor,
            Status = AuditStatus.Draft,
            Standard = valid.Standard,
            ChecklistVersion = valid.ChecklistVersion,
            Platform = valid.Platform ?? AuditPlatform.Web,
            Institution = valid.Institution,
            SampleRandomCount = template?.RandomCount,
            RequireSecondReview = request.RequireSecondReview ?? false,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Audits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{id}/audits/{audit.Id}", await AuditDto.LoadAsync(db, audit.Id, cancellationToken));
    }

    private static async Task<IResult> GetAudit(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Audits.AnyAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken))
        {
            return Results.NotFound();
        }

        return Results.Ok(await AuditDto.LoadAsync(db, auditId, cancellationToken));
    }

    private static async Task<IResult> UpdateAudit(
        Guid id,
        Guid auditId,
        AuditRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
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

        if (!request.TryValidate(audit.WcagVersion, audit.WcagLevel, audit.Date, audit.Standard, out var valid, out var errors, audit.ChecklistVersion))
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        audit.Name = valid.Name;
        audit.Date = valid.Date;
        audit.WcagVersion = valid.WcagVersion;
        audit.WcagLevel = valid.WcagLevel;
        audit.Auditor = valid.Auditor;
        audit.Platform = valid.Platform ?? audit.Platform;
        audit.Institution = valid.Institution;
        audit.Status = valid.Status ?? audit.Status;
        audit.RequireSecondReview = request.RequireSecondReview ?? audit.RequireSecondReview;
        if (audit.Status == AuditStatus.Completed && await AuditWorkspaceEndpoints.PendingReviewsAsync(db, audit, cancellationToken) is > 0 and var pending)
        {
            return AuditWorkspaceEndpoints.ReviewPendingProblem(pending);
        }

        if (audit.Status != AuditStatus.Draft && !audit.SampleFrozen)
        {
            audit.SampleFrozenAt = now;
            audit.SampleFrozenBy = UserId(context, users);
        }

        audit.UpdatedAt = now;
        if (audit.Status == AuditStatus.Completed)
        {
            // Completed is final: the audit is locked.
            AuditChecklistEndpoints.LockNow(audit, UserId(context, users), now);
            db.Record(context, SecurityEventKind.AuditLocked, audit.Name, projectId: id, recordType: "audit", recordId: audit.Id.ToString());
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await AuditDto.LoadAsync(db, audit.Id, cancellationToken));
    }

    private static async Task<IResult> DeleteAudit(
        Guid id, Guid auditId, HttpContext context, EqlioDbContext db, EvidenceStore store, CancellationToken cancellationToken)
    {
        var name = await db.Audits.Where(a => a.Id == auditId && a.ProjectId == id).Select(a => a.Name).FirstOrDefaultAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var deleted = await db.Audits.Where(a => a.Id == auditId && a.ProjectId == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        db.Record(context, SecurityEventKind.AuditDeleted, name, projectId: id, recordType: "audit", recordId: auditId.ToString());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        store.DeleteAudit(auditId);
        return Results.NoContent();
    }

    private static async Task<IResult> SuggestSample(
        Guid id, Guid auditId, SampleSuggestionRequest? request, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Audits.AnyAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken))
        {
            return Results.NotFound();
        }

        request ??= new SampleSuggestionRequest(null, null, null);
        var randomCount = request.RandomCount ?? SampleSuggester.DefaultRandomCount;
        if (randomCount is < 0 or > SampleSuggester.MaxRandomCount)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["randomCount"] = [$"Use 0 to {SampleSuggester.MaxRandomCount} pages."],
            });
        }

        var finished = db.Scans.AsNoTracking()
            .Where(s => s.ProjectId == id && s.Status != ScanStatus.Pending && s.Status != ScanStatus.Running)
            .Where(s => db.ScanPages.Any(p => p.ScanId == s.Id && p.Status == ScanPageStatus.Completed));
        Scan? scan;
        if (request.ScanId is { } scanId)
        {
            scan = await finished.FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken);
            if (scan is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["scanId"] = ["Choose a finished scan of this project that checked at least one page."],
                });
            }
        }
        else
        {
            // The latest scan of the whole site; a scan of one page only when there is none.
            scan = await finished
                .Where(s => s.Mode != ScanMode.Flow)
                .OrderByDescending(s => s.Mode == ScanMode.Site)
                .ThenByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var seed = request.Seed ?? RandomNumberGenerator.GetInt32(1, int.MaxValue);
        if (scan is null)
        {
            return Results.Ok(new SampleSuggestionDto(null, null, null, seed, randomCount, [], SampleSuggester.KeyTypes));
        }

        var pages = await db.ScanPages.AsNoTracking()
            .Where(p => p.ScanId == scan.Id &&
                (p.Status == ScanPageStatus.Completed ||
                 (p.Status == ScanPageStatus.Skipped && (p.Reason == ScanPageReason.NotHtml || p.Reason == ScanPageReason.SignInPage))))
            .Select(p => new { p.Url, p.FinalUrl, p.Title, p.Depth, p.Status, p.Reason })
            .ToListAsync(cancellationToken);
        var candidates = pages.Select(p => new SampleCandidate(
            p.FinalUrl ?? p.Url,
            p.Title,
            p.Depth,
            IsDocument: p.Reason == ScanPageReason.NotHtml,
            IsSignIn: p.Reason == ScanPageReason.SignInPage));
        var suggestion = SampleSuggester.Suggest(candidates, seed, randomCount);
        return Results.Ok(new SampleSuggestionDto(
            scan.Id,
            scan.Url,
            scan.FinishedAt ?? scan.CreatedAt,
            seed,
            randomCount,
            suggestion.Pages.Select(p => new SamplePageDto(p.Url, p.Title, p.PageType, p.Reason, null)).ToList(),
            suggestion.Missing));
    }

    private static async Task<IResult> SaveSample(
        Guid id,
        Guid auditId,
        SampleRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.Include(a => a.SamplePages)
            .FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        if (!request.TryValidate(out var pages, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (request.ScanId is { } scanId && !await db.Scans.AnyAsync(s => s.Id == scanId && s.ProjectId == id, cancellationToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["scanId"] = ["Choose a scan of this project."] });
        }

        var now = time.GetUtcNow();
        var userId = UserId(context, users);
        if (audit.SampleFrozen)
        {
            foreach (var change in SampleChanges(audit.SamplePages, pages))
            {
                change.AuditId = audit.Id;
                change.UserId = userId;
                change.ChangedAt = now;
                db.AuditSampleChanges.Add(change);
            }
        }

        // Replaced in place, so the pages that stay keep their ids.
        var byUrl = audit.SamplePages.ToDictionary(p => p.Url, StringComparer.Ordinal);
        var kept = new HashSet<string>(pages.Select(p => p.Url), StringComparer.Ordinal);
        foreach (var gone in audit.SamplePages.Where(p => !kept.Contains(p.Url)).ToList())
        {
            db.AuditSamplePages.Remove(gone);
        }

        for (var i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            if (!byUrl.TryGetValue(page.Url, out var stored))
            {
                stored = new AuditSamplePage { AuditId = audit.Id, Url = page.Url };
                db.AuditSamplePages.Add(stored);
            }

            stored.Position = i;
            stored.Title = page.Title;
            stored.PageType = page.PageType;
            stored.Reason = page.Reason;
            stored.Note = page.Note;
        }

        audit.SampleScanId = request.ScanId;
        audit.SampleSeed = request.Seed;
        audit.SampleRandomCount = request.RandomCount;
        audit.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await AuditDto.LoadAsync(db, audit.Id, cancellationToken));
    }

    private static async Task<IResult> FreezeSample(
        Guid id, Guid auditId, EqlioDbContext db, UserManager<EqlioUser> users, HttpContext context, TimeProvider time, CancellationToken cancellationToken)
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

        if (!audit.SampleFrozen)
        {
            audit.SampleFrozenAt = time.GetUtcNow();
            audit.SampleFrozenBy = UserId(context, users);
            audit.UpdatedAt = audit.SampleFrozenAt.Value;
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(await AuditDto.LoadAsync(db, audit.Id, cancellationToken));
    }

    /// <summary>The pages added, removed and changed from <paramref name="before"/> to <paramref name="after"/>.</summary>
    internal static IEnumerable<AuditSampleChange> SampleChanges(IReadOnlyCollection<AuditSamplePage> before, IReadOnlyList<SamplePageRequest.Valid> after)
    {
        var old = before.ToDictionary(p => p.Url, StringComparer.Ordinal);
        var urls = new HashSet<string>(after.Select(p => p.Url), StringComparer.Ordinal);
        foreach (var page in after)
        {
            if (!old.TryGetValue(page.Url, out var was))
            {
                yield return new AuditSampleChange { Kind = SampleChangeKind.Added, Url = page.Url, PageType = page.PageType, Reason = page.Reason };
            }
            else if (was.PageType != page.PageType || was.Reason != page.Reason || was.Title != page.Title || was.Note != page.Note)
            {
                yield return new AuditSampleChange { Kind = SampleChangeKind.Changed, Url = page.Url, PageType = page.PageType, Reason = page.Reason };
            }
        }

        foreach (var page in before.Where(p => !urls.Contains(p.Url)).OrderBy(p => p.Position))
        {
            yield return new AuditSampleChange { Kind = SampleChangeKind.Removed, Url = page.Url, PageType = page.PageType, Reason = page.Reason };
        }
    }

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;
}

/// <summary>The body of create and update. Left out on create: today, and the project's WCAG version and level.</summary>
/// <param name="Date">The day the audit is dated (yyyy-mm-dd).</param>
/// <param name="WcagVersion">2.0, 2.1 or 2.2.</param>
/// <param name="WcagLevel">A, AA or AAA.</param>
/// <param name="Status">
/// draft, inProgress or completed; left out it stays as it is (a new audit is a draft). Completed locks the audit, as
/// <c>POST …/lock</c> does.
/// </param>
/// <param name="Standard">
/// <c>wcag</c> (the default), <c>turkeyLevelA</c>, <c>en301549</c>, <c>bitv</c> or <c>rgaa</c>, chosen when the audit is
/// started; the Turkish checklist is audited against WCAG 2.2 Level A, the RGAA against WCAG 2.1 Levels A and AA.
/// </param>
/// <param name="Platform"><c>web</c> (the default) or <c>mobile</c>: what the checklist's questions name; left out on a change, it stays.</param>
/// <param name="Institution">The institution named in the review report.</param>
public record AuditRequest(
    string? Name,
    DateOnly? Date,
    string? WcagVersion,
    string? WcagLevel,
    string? Auditor,
    AuditStatus? Status,
    AuditStandard? Standard = null,
    AuditPlatform? Platform = null,
    string? Institution = null,
    string? ChecklistVersion = null,
    bool? RequireSecondReview = null,
    Guid? TemplateId = null)
{
    public sealed record Valid(
        string Name,
        DateOnly Date,
        string WcagVersion,
        string WcagLevel,
        string? Auditor,
        AuditStatus? Status,
        AuditStandard Standard,
        AuditPlatform? Platform,
        string? Institution,
        string? ChecklistVersion);

    /// <param name="current">The audit's standard when it is updated; null when it is started.</param>
    /// <param name="currentChecklistVersion">The audit's checklist or standard version when it is updated.</param>
    public bool TryValidate(
        string version, string level, DateOnly date, AuditStandard? current, out Valid valid, out Dictionary<string, string[]> errors,
        string? currentChecklistVersion)
    {
        errors = [];
        valid = null!;
        var name = Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > Audit.NameMaxLength)
        {
            errors["name"] = [$"Enter a name of at most {Audit.NameMaxLength} characters."];
        }

        var wcagVersion = string.IsNullOrWhiteSpace(WcagVersion) ? version : WcagVersion.Trim();
        if (!WcagCatalog.Versions.Contains(wcagVersion))
        {
            errors["wcagVersion"] = [$"Choose one of: {string.Join(", ", WcagCatalog.Versions)}."];
        }

        var wcagLevel = string.IsNullOrWhiteSpace(WcagLevel) ? level : WcagLevel.Trim();
        if (!WcagCatalog.Levels.Contains(wcagLevel))
        {
            errors["wcagLevel"] = [$"Choose one of: {string.Join(", ", WcagCatalog.Levels)}."];
        }

        var auditor = string.IsNullOrWhiteSpace(Auditor) ? null : Auditor.Trim();
        if (auditor?.Length > Audit.AuditorMaxLength)
        {
            errors["auditor"] = [$"Use at most {Audit.AuditorMaxLength} characters."];
        }

        if (Status is { } status && !Enum.IsDefined(status))
        {
            errors["status"] = ["Choose draft, inProgress or completed."];
        }

        var standard = Standard ?? current ?? AuditStandard.Wcag;
        if (!Enum.IsDefined(standard))
        {
            errors["standard"] = ["Choose wcag, turkeyLevelA or en301549."];
        }
        else if (current is { } was && standard != was)
        {
            errors["standard"] = ["The standard is chosen when the audit is started and cannot be changed."];
        }

        if (Platform is { } platform && !Enum.IsDefined(platform))
        {
            errors["platform"] = ["Choose web or mobile."];
        }

        var institution = string.IsNullOrWhiteSpace(Institution) ? null : Institution.Trim();
        if (institution?.Length > Audit.InstitutionMaxLength)
        {
            errors["institution"] = [$"Use at most {Audit.InstitutionMaxLength} characters."];
        }

        if (standard == AuditStandard.TurkeyLevelA)
        {
            // The checklist is written against WCAG 2.2 Level A; the audit's criteria follow it.
            if (!string.IsNullOrWhiteSpace(WcagVersion) && WcagVersion.Trim() != TurkeyChecklist.Current.WcagVersion ||
                !string.IsNullOrWhiteSpace(WcagLevel) && WcagLevel.Trim() != TurkeyChecklist.Current.WcagLevel)
            {
                errors["wcagVersion"] = ["The Turkish checklist is audited against WCAG 2.2 Level A."];
            }

            wcagVersion = TurkeyChecklist.Current.WcagVersion;
            wcagLevel = TurkeyChecklist.Current.WcagLevel;
        }

        var checklistVersion = current is null
            ? standard == AuditStandard.TurkeyLevelA ? TurkeyChecklist.CurrentVersion : null
            : currentChecklistVersion;
        var requestedVersion = string.IsNullOrWhiteSpace(ChecklistVersion) ? null : ChecklistVersion.Trim();
        if (standard is AuditStandard.En301549 or AuditStandard.Bitv)
        {
            // The version of the standard is chosen when the audit is started; its chapter 9 decides the WCAG version and level.
            if (current is null)
            {
                checklistVersion = requestedVersion ?? En301549.DefaultVersion;
                if (En301549.Find(checklistVersion) is null)
                {
                    errors["checklistVersion"] = [$"Choose one of: {string.Join(", ", En301549.Versions)}."];
                    checklistVersion = En301549.DefaultVersion;
                }
            }
            else if (requestedVersion is not null && requestedVersion != checklistVersion)
            {
                errors["checklistVersion"] = ["The version of the standard is chosen when the audit is started and cannot be changed."];
            }

            var en = En301549.Find(checklistVersion) ?? En301549.Default;
            if (!string.IsNullOrWhiteSpace(WcagVersion) && WcagVersion.Trim() != en.WcagVersion ||
                !string.IsNullOrWhiteSpace(WcagLevel) && WcagLevel.Trim() != en.WcagLevel)
            {
                errors["wcagVersion"] = [$"EN 301 549 V{en.Version} is audited against WCAG {en.WcagVersion} Level {en.WcagLevel}."];
            }

            wcagVersion = en.WcagVersion;
            wcagLevel = en.WcagLevel;
        }
        else if (standard == AuditStandard.Rgaa)
        {
            // Eqlio keeps one version of the RGAA; its criteria refer to WCAG 2.1 and cover Levels A and AA.
            if (current is null)
            {
                checklistVersion = Rgaa.Version;
            }

            if (requestedVersion is not null && requestedVersion != (checklistVersion ?? Rgaa.Version))
            {
                errors["checklistVersion"] = [$"The RGAA is audited in version {Rgaa.Version}."];
            }

            if (!string.IsNullOrWhiteSpace(WcagVersion) && WcagVersion.Trim() != Rgaa.WcagVersion ||
                !string.IsNullOrWhiteSpace(WcagLevel) && WcagLevel.Trim() != Rgaa.WcagLevel)
            {
                errors["wcagVersion"] = [$"The RGAA {Rgaa.Version} refers to WCAG {Rgaa.WcagVersion} Levels A and AA."];
            }

            wcagVersion = Rgaa.WcagVersion;
            wcagLevel = Rgaa.WcagLevel;
        }
        else if (requestedVersion is not null && requestedVersion != checklistVersion)
        {
            errors["checklistVersion"] = ["Only an audit against EN 301 549, under BITV 2.0 or under the RGAA takes a version of its standard."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        valid = new Valid(name, Date ?? date, wcagVersion, wcagLevel, auditor, Status, standard, Platform, institution, checklistVersion);
        return true;
    }
}

/// <param name="ScanId">The scan to suggest from; left out, the latest scan of the whole site (or of one page when there is none).</param>
/// <param name="Seed">The seed of the random pages; left out, a new one. The same seed on the same scan picks the same pages.</param>
/// <param name="RandomCount">How many random pages, 0 to 50; 5 when left out.</param>
public record SampleSuggestionRequest(Guid? ScanId, int? Seed, int? RandomCount);

/// <param name="ScanId">The scan the pages come from; empty when the project has no finished scan that checked a page.</param>
/// <param name="Missing">The key page types no page was found for; add them by hand.</param>
public record SampleSuggestionDto(
    Guid? ScanId,
    string? ScanUrl,
    DateTimeOffset? ScanFinishedAt,
    int Seed,
    int RandomCount,
    IReadOnlyList<SamplePageDto> Pages,
    IReadOnlyList<SamplePageType> Missing);

/// <param name="PageType">home, signIn, contact, search, sitemap, help, legal, accessibilityStatement, service, form, document or other.</param>
/// <param name="Reason">suggested, random or manual.</param>
public record SamplePageDto(string Url, string? Title, SamplePageType PageType, SamplePageReason Reason, string? Note);

/// <summary>A page of the sample as sent to be saved.</summary>
public record SamplePageRequest(string? Url, string? Title, SamplePageType? PageType, SamplePageReason? Reason, string? Note)
{
    public sealed record Valid(string Url, string? Title, SamplePageType PageType, SamplePageReason Reason, string? Note);
}

/// <summary>The whole sample, replacing the stored one.</summary>
/// <param name="ScanId">The scan the suggestion came from, kept with the seed so the random pages can be drawn again.</param>
public record SampleRequest(IReadOnlyList<SamplePageRequest>? Pages, Guid? ScanId, int? Seed, int? RandomCount)
{
    public bool TryValidate(out List<SamplePageRequest.Valid> pages, out Dictionary<string, string[]> errors)
    {
        errors = [];
        pages = [];
        var list = Pages ?? [];
        if (list.Count > AuditSamplePage.MaxPerAudit)
        {
            errors["pages"] = [$"A sample can have at most {AuditSamplePage.MaxPerAudit} pages."];
            return false;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < list.Count; i++)
        {
            var page = list[i];
            var key = $"pages[{i}]";
            if (!ScanUrl.TryNormalize(page.Url, out var url))
            {
                errors[$"{key}.url"] = ["Enter a full http or https address."];
                continue;
            }

            if (!seen.Add(url))
            {
                errors[$"{key}.url"] = ["This address is already in the sample."];
                continue;
            }

            if (page.PageType is not { } type || !Enum.IsDefined(type))
            {
                errors[$"{key}.pageType"] = ["Choose a page type."];
                continue;
            }

            if (page.Reason is not { } reason || !Enum.IsDefined(reason))
            {
                errors[$"{key}.reason"] = ["Choose suggested, random or manual."];
                continue;
            }

            var title = string.IsNullOrWhiteSpace(page.Title) ? null : page.Title.Trim();
            if (title?.Length > AuditSamplePage.TitleMaxLength)
            {
                title = title[..AuditSamplePage.TitleMaxLength];
            }

            var note = string.IsNullOrWhiteSpace(page.Note) ? null : page.Note.Trim();
            if (note?.Length > AuditSamplePage.NoteMaxLength)
            {
                errors[$"{key}.note"] = [$"Use at most {AuditSamplePage.NoteMaxLength} characters."];
                continue;
            }

            pages.Add(new SamplePageRequest.Valid(url, title, type, reason, note));
        }

        if (RandomCount is < 0 or > SampleSuggester.MaxRandomCount)
        {
            errors["randomCount"] = [$"Use 0 to {SampleSuggester.MaxRandomCount} pages."];
        }

        return errors.Count == 0;
    }
}

public record AuditSummaryDto(
    Guid Id,
    string Name,
    DateOnly Date,
    string WcagVersion,
    string WcagLevel,
    string? Auditor,
    AuditStatus Status,
    AuditStandard Standard,
    string? ChecklistVersion,
    AuditPlatform Platform,
    int PageCount,
    DateTimeOffset? SampleFrozenAt,
    DateTimeOffset? LockedAt,
    DateTimeOffset UpdatedAt,
    int Round = 1,
    Guid? PreviousAuditId = null);

/// <param name="User">The e-mail address of who made the change; empty once the account is deleted.</param>
public record SampleChangeDto(SampleChangeKind Kind, string Url, SamplePageType PageType, SamplePageReason Reason, string? User, DateTimeOffset ChangedAt);

/// <param name="ScanId">The scan the sample was suggested from; empty for a sample entered by hand or once the scan is deleted.</param>
/// <param name="Seed">The seed of the random pages: suggesting again from the same scan with it gives the same pages.</param>
/// <param name="FrozenBy">The e-mail address of who froze the sample.</param>
/// <param name="Changes">The changes made after the sample was frozen, newest first (at most 200).</param>
public record SampleDto(
    Guid? ScanId,
    int? Seed,
    int? RandomCount,
    DateTimeOffset? FrozenAt,
    string? FrozenBy,
    IReadOnlyList<SamplePageDto> Pages,
    IReadOnlyList<SampleChangeDto> Changes);

/// <param name="Standard"><c>wcag</c>, <c>turkeyLevelA</c> or <c>en301549</c>.</param>
/// <param name="ChecklistVersion">
/// For the Turkish checklist, the version of the list the audit answers; for EN 301 549, the version of the standard.
/// </param>
public record AuditDto(
    Guid Id,
    Guid ProjectId,
    string Name,
    DateOnly Date,
    string WcagVersion,
    string WcagLevel,
    string? Auditor,
    AuditStatus Status,
    AuditStandard Standard,
    string? ChecklistVersion,
    AuditPlatform Platform,
    string? Institution,
    SampleDto Sample,
    DateTimeOffset? LockedAt,
    string? LockedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool RequireSecondReview = false,
    int Round = 1,
    Guid? PreviousAuditId = null,
    Guid? NextAuditId = null)
{
    public static async Task<AuditDto> LoadAsync(EqlioDbContext db, Guid auditId, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstAsync(a => a.Id == auditId, cancellationToken);
        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == auditId)
            .OrderBy(p => p.Position)
            .Select(p => new SamplePageDto(p.Url, p.Title, p.PageType, p.Reason, p.Note))
            .ToListAsync(cancellationToken);
        var changes = await db.AuditSampleChanges.AsNoTracking()
            .Where(c => c.AuditId == auditId)
            .OrderByDescending(c => c.ChangedAt)
            .ThenByDescending(c => c.Id)
            .Take(AuditEndpoints.ChangeListLimit)
            .Select(c => new SampleChangeDto(
                c.Kind, c.Url, c.PageType, c.Reason, db.Users.Where(u => u.Id == c.UserId).Select(u => u.Email).FirstOrDefault(), c.ChangedAt))
            .ToListAsync(cancellationToken);
        var frozenBy = audit.SampleFrozenBy is { } by
            ? await db.Users.Where(u => u.Id == by).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken)
            : null;
        var lockedBy = audit.LockedBy is { } locker
            ? await db.Users.Where(u => u.Id == locker).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken)
            : null;
        return new AuditDto(
            audit.Id,
            audit.ProjectId,
            audit.Name,
            audit.Date,
            audit.WcagVersion,
            audit.WcagLevel,
            audit.Auditor,
            audit.Status,
            audit.Standard,
            audit.ChecklistVersion,
            audit.Platform,
            audit.Institution,
            new SampleDto(audit.SampleScanId, audit.SampleSeed, audit.SampleRandomCount, audit.SampleFrozenAt, frozenBy, pages, changes),
            audit.LockedAt,
            lockedBy,
            audit.CreatedAt,
            audit.UpdatedAt,
            audit.RequireSecondReview,
            audit.Round,
            audit.PreviousAuditId,
            await db.Audits.Where(a => a.PreviousAuditId == audit.Id).OrderBy(a => a.CreatedAt).Select(a => (Guid?)a.Id).FirstOrDefaultAsync(cancellationToken));
    }
}
