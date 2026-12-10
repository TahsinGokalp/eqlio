using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Ai.Review;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Flows;
using Eqlio.Core.Issues;
using Eqlio.Core.Organization;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Ai;

/// <param name="Kinds">The reviews to run: <c>altText</c>, <c>links</c>, <c>headings</c>, <c>plainLanguage</c>.</param>
/// <param name="AuditId">Limit the pages to this audit's sample; null for every page the scan checked.</param>
public record AiReviewPlanRequest(IReadOnlyList<string>? Kinds, Guid? AuditId);

/// <param name="Lang">The interface language: the findings' reasons are written in it.</param>
/// <param name="ConfirmSignedIn">The person agreed that pages behind the project's sign-in go to the provider.</param>
public record AiReviewStartRequest(IReadOnlyList<string>? Kinds, Guid? AuditId, string? Lang, bool ConfirmSignedIn);

/// <param name="Requests">The most requests the run sends: one per page and kind with something to judge.</param>
/// <param name="ByKind">The same, per kind.</param>
public record AiReviewPlanDto(int Pages, int Requests, IReadOnlyDictionary<string, int> ByKind, int EstimatedInputTokens);

/// <param name="Available">The installation offers this review.</param>
/// <param name="Configured">Its task has a model: <c>altText</c> for text alternatives, <c>review</c> for the others.</param>
public record AiReviewKindDto(string Kind, bool Available, bool Configured, string Task, string? Provider, string? Model);

public record AiReviewAuditDto(Guid Id, string Name, int Pages);

public record AiReviewRunDto(
    Guid Id,
    AiReviewRunStatus Status,
    IReadOnlyList<string> Kinds,
    Guid? AuditId,
    int Pages,
    int PagesDone,
    int PagesFailed,
    int RequestsPlanned,
    int RequestsSent,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record AiReviewFindingDto(
    long Id,
    Guid RunId,
    long PageId,
    string PageUrl,
    string Kind,
    string? Selector,
    string Excerpt,
    string Problem,
    string? Suggestion,
    AiReviewConfidence Confidence,
    bool HasImage,
    AiReviewFindingStatus Status,
    long? IssueId,
    string? Model,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset CreatedAt);

/// <param name="SignInRequired">The project signs in to its site, so its pages need a separate confirmation before they are sent.</param>
public record AiReviewOverviewDto(
    IReadOnlyList<AiReviewKindDto> Kinds,
    bool SignInRequired,
    int Pages,
    IReadOnlyList<AiReviewAuditDto> Audits,
    IReadOnlyList<AiReviewRunDto> Runs,
    IReadOnlyList<AiReviewFindingDto> Findings);

/// <param name="Status"><c>open</c> or <c>dismissed</c>; accepting is done by recording an issue.</param>
public record AiReviewDecisionRequest(string? Status);

/// <param name="Criterion">The WCAG success criterion, such as <c>2.4.4</c>; by default the one the kind is about.</param>
/// <param name="Impact"><c>critical</c>, <c>serious</c>, <c>moderate</c> or <c>minor</c>; by default <c>moderate</c>.</param>
public record AiReviewIssueRequest(string? Title, string? Criterion, string? Impact);

public record AiReviewIssueDto(long IssueId, AiReviewFindingDto Finding);

public record AiReviewSettingsDto(bool AltText, bool Links, bool Headings, bool PlainLanguage);

/// <summary>
/// AI review of what rules cannot judge (AI-08): whether text alternatives fit their images, link texts make sense on
/// their own, headings and labels describe their content, and the text is plain. A person starts a review after seeing
/// how many requests it sends; its findings are suggestions with a reason and a confidence, kept apart from the issues
/// and out of the score, until a person records one as an issue.
/// </summary>
public static class AiReviewEndpoints
{
    /// <summary>The most pages one run may read.</summary>
    public const int MaxPages = 200;

    /// <summary>A run that has not moved for this long is taken to be lost, and another may start.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(30);

    /// <summary>The criterion an accepted finding of each kind fails by default.</summary>
    public static string DefaultCriterion(AiReviewKind kind) => kind switch
    {
        AiReviewKind.AltText => "1.1.1",
        AiReviewKind.Links => "2.4.4",
        AiReviewKind.Headings => "2.4.6",
        _ => "3.1.5",
    };

    public static void MapAiReviewEndpoints(this RouteGroupBuilder api)
    {
        var scan = api.MapGroup("/scans/{scanId:guid}/ai-review").WithTags("AI");
        scan.MapGet("/", Overview)
            .WithSummary("The AI reviews offered, the runs of the scan and their findings")
            .Produces<AiReviewOverviewDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scan.MapPost("/plan", Plan)
            .RequireRole(UserRole.Viewer)
            .WithSummary("How many pages and requests a review would take, before it is started; sends nothing")
            .Produces<AiReviewPlanDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scan.MapPost("/", Start)
            .WithSummary("Start a review of the scan's pages; the pages' contents go to the provider of each kind's task")
            .Produces<AiReviewPlanDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);

        var finding = api.MapGroup("/ai-review/findings/{findingId:long}").WithTags("AI");
        finding.MapPut("/status", Decide)
            .WithSummary("Dismiss a finding as not a problem, or open it again")
            .Produces<AiReviewFindingDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        finding.MapPost("/issue", RecordIssue)
            .WithSummary("Record a finding as a manual issue of the project, marked as coming from the AI review")
            .Produces<AiReviewIssueDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        finding.MapGet("/image", Image)
            .WithSummary("The image the model saw, for a finding about a text alternative")
            .Produces(StatusCodes.Status200OK, contentType: "image/jpeg")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapGet("/ai/review", Settings).RequireRole(UserRole.Admin).WithTags("AI")
            .WithSummary("Which kinds of AI review the installation offers")
            .Produces<AiReviewSettingsDto>();
        api.MapPut("/ai/review", SaveSettings).RequireRole(UserRole.Admin).WithTags("AI")
            .WithSummary("Switch kinds of AI review on or off")
            .Produces<AiReviewSettingsDto>();
    }

    private static bool TryKinds(IReadOnlyList<string>? names, out List<AiReviewKind> kinds, out Dictionary<string, string[]> errors)
    {
        var known = Enum.GetValues<AiReviewKind>().ToDictionary(AiReviewer.Name);
        kinds = [];
        errors = [];
        foreach (var name in names ?? [])
        {
            if (!known.TryGetValue(name, out var kind))
            {
                errors["kinds"] = ["Use altText, links, headings or plainLanguage."];
                return false;
            }

            if (!kinds.Contains(kind))
            {
                kinds.Add(kind);
            }
        }

        if (kinds.Count == 0)
        {
            errors["kinds"] = ["Choose at least one review."];
            return false;
        }

        kinds.Sort();
        return true;
    }

    private sealed record PlannedPage(long PageId, List<AiReviewKind> Kinds);

    /// <summary>The pages a run covers, with the kinds it would ask about on each; null when the audit is not the project's.</summary>
    private static async Task<List<PlannedPage>?> PlanAsync(
        EqlioDbContext db, Guid scanId, Guid projectId, Guid? auditId, IReadOnlyList<AiReviewKind> kinds, CancellationToken cancellationToken)
    {
        var pages = await (
                from page in db.ScanPages.AsNoTracking()
                where page.ScanId == scanId && page.Status == ScanPageStatus.Completed
                join inventory in db.ScanPageInventories.AsNoTracking() on page.Id equals inventory.PageId into inventories
                from inventory in inventories.DefaultIfEmpty()
                orderby page.Id
                select new { page.Id, page.Url, page.FinalUrl, Inventory = inventory == null ? null : inventory.Data })
            .ToListAsync(cancellationToken);

        if (auditId is { } id)
        {
            var sample = await db.Audits.AsNoTracking()
                .Where(a => a.Id == id && a.ProjectId == projectId)
                .Select(a => a.SamplePages.Select(p => p.Url).ToList())
                .FirstOrDefaultAsync(cancellationToken);
            if (sample is null)
            {
                return null;
            }

            var urls = sample.ToHashSet(StringComparer.Ordinal);
            pages = [.. pages.Where(p => urls.Contains(p.Url) || (p.FinalUrl is not null && urls.Contains(p.FinalUrl)))];
        }

        return
        [
            .. pages
                .Take(MaxPages)
                .Select(p => new PlannedPage(p.Id, [.. kinds.Where(k => AiReviewItems.Planned(k, p.Inventory))])),
        ];
    }

    private static AiReviewPlanDto PlanDto(IReadOnlyList<PlannedPage> pages, IReadOnlyList<AiReviewKind> kinds) => new(
        pages.Count,
        pages.Sum(p => p.Kinds.Count),
        kinds.ToDictionary(AiReviewer.Name, k => pages.Count(p => p.Kinds.Contains(k))),
        pages.Sum(p => p.Kinds.Sum(AiReviewPrompt.EstimatedInputTokens)));

    private static Task<Guid?> ProjectOfAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken) =>
        db.Scans.AsNoTracking().Where(s => s.Id == scanId).Select(s => (Guid?)s.ProjectId).FirstOrDefaultAsync(cancellationToken);

    private static Task<bool> SignInRequiredAsync(EqlioDbContext db, Guid projectId, CancellationToken cancellationToken) =>
        db.Projects.AsNoTracking()
            .Where(p => p.Id == projectId)
            .AnyAsync(p => p.Authentication != null
                || db.UserFlows.Any(f => f.ProjectId == p.Id && f.Kind == UserFlowKind.SignIn), cancellationToken);

    private static async Task<AiReviewSettings> SettingsAsync(EqlioDbContext db, CancellationToken cancellationToken) =>
        (await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken))?.AiReview ?? new AiReviewSettings();

    private static async Task<IResult> Overview(Guid scanId, EqlioDbContext db, AiService ai, CancellationToken cancellationToken)
    {
        if (await ProjectOfAsync(db, scanId, cancellationToken) is not { } projectId)
        {
            return Results.NotFound();
        }

        var settings = await SettingsAsync(db, cancellationToken);
        var kinds = new List<AiReviewKindDto>();
        foreach (var kind in Enum.GetValues<AiReviewKind>())
        {
            var task = AiReviewer.TaskFor(kind);
            string? provider = null, model = null;
            try
            {
                var (setting, found) = await ai.ModelAsync(task, cancellationToken);
                (provider, model) = (found.Name, setting.Model);
            }
            catch (AiNotConfiguredException)
            {
            }

            kinds.Add(new AiReviewKindDto(AiReviewer.Name(kind), settings.IsOn(kind), model is not null, AiTaskNames.Name(task), provider, model));
        }

        var pages = await db.ScanPages.CountAsync(p => p.ScanId == scanId && p.Status == ScanPageStatus.Completed, cancellationToken);
        var scanUrls = await db.ScanPages.AsNoTracking()
            .Where(p => p.ScanId == scanId && p.Status == ScanPageStatus.Completed)
            .Select(p => p.FinalUrl ?? p.Url)
            .ToListAsync(cancellationToken);
        var audits = await db.Audits.AsNoTracking()
            .Where(a => a.ProjectId == projectId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new { a.Id, a.Name, Urls = a.SamplePages.Select(p => p.Url).ToList() })
            .ToListAsync(cancellationToken);

        return Results.Ok(new AiReviewOverviewDto(
            kinds,
            await SignInRequiredAsync(db, projectId, cancellationToken),
            pages,
            [.. audits
                .Select(a => new AiReviewAuditDto(a.Id, a.Name, a.Urls.Count(scanUrls.Contains)))
                .Where(a => a.Pages > 0)],
            await RunsAsync(db, scanId, cancellationToken),
            await FindingsAsync(db, scanId, null, cancellationToken)));
    }

    private static async Task<List<AiReviewRunDto>> RunsAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken)
    {
        var runs = await db.AiReviewRuns.AsNoTracking()
            .Where(r => r.ScanId == scanId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .Select(r => new
            {
                Run = r,
                Pages = r.Pages.Count,
                Done = r.Pages.Count(p => p.Status == AiReviewPageStatus.Done),
                Failed = r.Pages.Count(p => p.Status == AiReviewPageStatus.Failed),
            })
            .ToListAsync(cancellationToken);
        return
        [
            .. runs.Select(r => new AiReviewRunDto(
                r.Run.Id, r.Run.Status, [.. r.Run.Kinds.Select(AiReviewer.Name)], r.Run.AuditId, r.Pages, r.Done, r.Failed,
                r.Run.RequestsPlanned, r.Run.RequestsSent, r.Run.CreatedAt, r.Run.UpdatedAt)),
        ];
    }

    private static async Task<List<AiReviewFindingDto>> FindingsAsync(
        EqlioDbContext db, Guid? scanId, long? findingId, CancellationToken cancellationToken)
    {
        var query = db.AiReviewFindings.AsNoTracking().AsQueryable();
        query = findingId is { } id ? query.Where(f => f.Id == id) : query.Where(f => f.ScanId == scanId);
        var rows = await (
                from f in query
                join page in db.ScanPages on f.PageId equals page.Id
                orderby f.PageId, f.Kind, f.Id
                select new
                {
                    Finding = f,
                    Url = page.FinalUrl ?? page.Url,
                    IssueId = db.Issues.Where(i => i.AiReviewFindingId == f.Id).Select(i => (long?)i.Id).FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(r => Dto(r.Finding, r.Url, r.IssueId))];
    }

    private static AiReviewFindingDto Dto(AiReviewFinding f, string url, long? issueId) => new(
        f.Id, f.RunId, f.PageId, url, AiReviewer.Name(f.Kind), f.Selector, f.Excerpt, f.Problem, f.Suggestion, f.Confidence,
        f.ImagePath is not null, f.Status, issueId, f.Model, f.ReviewedAt, f.CreatedAt);

    private static async Task<IResult> Plan(Guid scanId, AiReviewPlanRequest request, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!TryKinds(request.Kinds, out var kinds, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await ProjectOfAsync(db, scanId, cancellationToken) is not { } projectId)
        {
            return Results.NotFound();
        }

        var pages = await PlanAsync(db, scanId, projectId, request.AuditId, kinds, cancellationToken);
        return pages is null
            ? Results.ValidationProblem(new Dictionary<string, string[]> { ["auditId"] = ["No such audit in this project."] })
            : Results.Ok(PlanDto(pages, kinds));
    }

    private static async Task<IResult> Start(
        Guid scanId,
        AiReviewStartRequest request,
        HttpContext context,
        EqlioDbContext db,
        AiService ai,
        IAiReviewQueue queue,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var language = request.Lang ?? "en";
        if (!ExplanationPrompt.SupportedLanguages.Contains(language))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lang"] = [$"Use one of: {string.Join(", ", ExplanationPrompt.SupportedLanguages)}."],
            });
        }

        if (!TryKinds(request.Kinds, out var kinds, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await ProjectOfAsync(db, scanId, cancellationToken) is not { } projectId)
        {
            return Results.NotFound();
        }

        var settings = await SettingsAsync(db, cancellationToken);
        if (kinds.Any(k => !settings.IsOn(k)))
        {
            return Results.Conflict(new ErrorCodeDto("reviewOff"));
        }

        foreach (var task in kinds.Select(AiReviewer.TaskFor).Distinct())
        {
            try
            {
                await ai.ModelAsync(task, cancellationToken);
            }
            catch (AiNotConfiguredException)
            {
                return Results.Conflict(new ErrorCodeDto("notConfigured"));
            }
        }

        // Pages behind a sign-in may show what only signed-in people should see; they leave only when the person
        // says so, on top of starting the review.
        if (!request.ConfirmSignedIn && await SignInRequiredAsync(db, projectId, cancellationToken))
        {
            return Results.Conflict(new ErrorCodeDto("signInConfirmationRequired"));
        }

        var now = time.GetUtcNow();
        if (await db.AiReviewRuns.AnyAsync(
                r => r.ScanId == scanId && r.Status != AiReviewRunStatus.Completed && r.UpdatedAt > now - StaleAfter, cancellationToken))
        {
            return Results.Conflict(new ErrorCodeDto("running"));
        }

        var pages = await PlanAsync(db, scanId, projectId, request.AuditId, kinds, cancellationToken);
        if (pages is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["auditId"] = ["No such audit in this project."] });
        }

        var plan = PlanDto(pages, kinds);
        if (plan.Requests == 0)
        {
            return Results.Conflict(new ErrorCodeDto("nothingToReview"));
        }

        var run = new AiReviewRun
        {
            Id = Guid.CreateVersion7(),
            ScanId = scanId,
            Kinds = kinds,
            Language = language,
            AuditId = request.AuditId,
            Status = AiReviewRunStatus.Reading,
            RequestsPlanned = plan.Requests,
            SignedInConfirmed = request.ConfirmSignedIn,
            RequestedById = context.CurrentUser().Id,
            CreatedAt = now,
            UpdatedAt = now,
            Pages = [.. pages.Where(p => p.Kinds.Count > 0).Select(p => new AiReviewPage
            {
                PageId = p.PageId,
                Kinds = p.Kinds,
                Status = AiReviewPageStatus.Queued,
                UpdatedAt = now,
            })],
        };
        db.AiReviewRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);
        queue.Read(run.Id);
        return Results.Accepted(value: plan with { Pages = run.Pages.Count });
    }

    private static async Task<IResult> Decide(
        long findingId, AiReviewDecisionRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        AiReviewFindingStatus? status = request.Status switch
        {
            "open" => AiReviewFindingStatus.Open,
            "dismissed" => AiReviewFindingStatus.Dismissed,
            _ => null,
        };
        if (status is not { } decision)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Use open or dismissed."] });
        }

        var finding = await db.AiReviewFindings.FirstOrDefaultAsync(f => f.Id == findingId, cancellationToken);
        if (finding is null)
        {
            return Results.NotFound();
        }

        if (finding.Status == AiReviewFindingStatus.Accepted)
        {
            return Results.Conflict(new ErrorCodeDto("recorded"));
        }

        finding.Status = decision;
        finding.ReviewedAt = decision == AiReviewFindingStatus.Open ? null : time.GetUtcNow();
        finding.ReviewedById = decision == AiReviewFindingStatus.Open ? null : context.CurrentUser().Id;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok((await FindingsAsync(db, null, findingId, cancellationToken))[0]);
    }

    private static async Task<IResult> RecordIssue(
        long findingId, AiReviewIssueRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
        if (title?.Length > Issue.TitleMaxLength)
        {
            errors["title"] = [$"Use at most {Issue.TitleMaxLength} characters."];
        }

        if (request.Criterion is { } criterion && WcagCatalog.Find(criterion) is null)
        {
            errors["criterion"] = ["Use the number of a WCAG success criterion, such as 2.4.4."];
        }

        var impact = request.Impact ?? "moderate";
        if (!IssueQuery.ImpactOrder.Contains(impact))
        {
            errors["impact"] = ["Use critical, serious, moderate or minor."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var found = await (
                from f in db.AiReviewFindings
                where f.Id == findingId
                join scan in db.Scans on f.ScanId equals scan.Id
                join page in db.ScanPages on f.PageId equals page.Id
                select new { Finding = f, scan.ProjectId, Url = page.FinalUrl ?? page.Url })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return Results.NotFound();
        }

        var finding = found.Finding;
        if (finding.Status == AiReviewFindingStatus.Accepted ||
            await db.Issues.AnyAsync(i => i.AiReviewFindingId == findingId, cancellationToken))
        {
            return Results.Conflict(new ErrorCodeDto("recorded"));
        }

        var now = time.GetUtcNow();
        title ??= finding.Problem.Length <= Issue.TitleMaxLength ? finding.Problem : finding.Problem[..(Issue.TitleMaxLength - 1)] + "…";
        var note = $"{finding.Excerpt}\n\n{finding.Problem}" + (finding.Suggestion is null ? string.Empty : $"\n\n→ {finding.Suggestion}");
        if (note.Length > Issue.NoteMaxLength)
        {
            note = note[..(Issue.NoteMaxLength - 1)] + "…";
        }

        var issue = new Issue
        {
            ProjectId = found.ProjectId,
            Fingerprint = $"manual-{Guid.CreateVersion7():N}",
            Signature = $"aireview|{finding.Id}|{finding.Kind}|{found.Url}|{finding.Selector}",
            Kind = ScanIssueKind.Violation,
            RuleId = Issue.ManualRuleId,
            Source = IssueSource.Manual,
            AiReview = finding.Kind,
            AiReviewFindingId = finding.Id,
            Criterion = request.Criterion ?? DefaultCriterion(finding.Kind),
            Title = title,
            PageUrl = found.Url,
            Selector = finding.Selector,
            Impact = impact,
            Note = note,
            FirstSeenAt = now,
            LastSeenAt = now,
            StatusChangedAt = now,
        };
        if (issue.Signature.Length > Issue.SignatureMaxLength)
        {
            issue.Signature = issue.Signature[..Issue.SignatureMaxLength];
        }

        var userId = context.CurrentUser().Id;
        finding.Status = AiReviewFindingStatus.Accepted;
        finding.ReviewedAt = now;
        finding.ReviewedById = userId;
        db.Issues.Add(issue);
        await db.SaveChangesAsync(cancellationToken);
        db.IssueStatusChanges.Add(new IssueStatusChange
        {
            IssueId = issue.Id,
            FromStatus = IssueStatus.Open,
            ToStatus = IssueStatus.Open,
            NoteChanged = true,
            Note = note,
            Cause = IssueStatusCause.Manual,
            UserId = userId,
            ChangedAt = now,
        });
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/issues/{issue.Id}",
            new AiReviewIssueDto(issue.Id, Dto(finding, found.Url, issue.Id)));
    }

    private static async Task<IResult> Image(long findingId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.AiReviewFindings.AsNoTracking()
            .Where(f => f.Id == findingId)
            .Select(f => f.ImagePath)
            .FirstOrDefaultAsync(cancellationToken);
        return evidence.Resolve(path) is { } full && File.Exists(full)
            ? Results.File(full, "image/jpeg")
            : Results.NotFound();
    }

    private static async Task<IResult> Settings(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var s = await SettingsAsync(db, cancellationToken);
        return Results.Ok(new AiReviewSettingsDto(s.AltText, s.Links, s.Headings, s.PlainLanguage));
    }

    private static async Task<IResult> SaveSettings(
        AiReviewSettingsDto request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        settings.AiReview = new AiReviewSettings
        {
            AltText = request.AltText,
            Links = request.Links,
            Headings = request.Headings,
            PlainLanguage = request.PlainLanguage,
        };
        settings.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(request);
    }
}
