using Eqlio.Core.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Audits;

/// <summary>
/// The guided tests of an audit: step-by-step checks done by hand on a sample page (or the whole site), with the
/// scanned page's images, headings, fields and media listed, and their answers recorded as checklist results
/// (see <c>docs/guided-tests.md</c>).
/// </summary>
public static class GuidedTestEndpoints
{
    public static void MapGuidedTestEndpoints(this RouteGroupBuilder api)
    {
        var guided = api.MapGroup("/projects/{id:guid}/audits/{auditId:guid}/guided").WithTags("Audits");
        guided.MapGet("/", Overview)
            .WithSummary("The guided tests of an audit with their progress on each sample page and for the whole site")
            .Produces<GuidedOverviewDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        guided.MapGet("/{test}", Test)
            .WithSummary("One guided test on a sample page: its steps and answers, the scanned page's contents and the result per criterion")
            .Produces<GuidedTestDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        guided.MapPut("/{test}/answers", Answer)
            .WithSummary("Answer a step of a guided test, or one item it lists; no answer removes it")
            .Produces<GuidedTestDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        guided.MapPost("/{test}/apply", Apply)
            .WithSummary("Record the guided tests' results for the criteria of a test as checklist results of the page")
            .Produces<GuidedApplyDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Overview(Guid id, Guid auditId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null)
        {
            return Results.NotFound();
        }

        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == auditId)
            .OrderBy(p => p.Position)
            .Select(p => new GuidedPageDto(p.Url, p.Title, p.PageType))
            .ToListAsync(cancellationToken);
        var answers = await db.AuditGuidedAnswers.AsNoTracking().Where(a => a.AuditId == auditId).ToListAsync(cancellationToken);
        var inventories = await InventoriesAsync(db, audit, [.. answers.Select(a => a.PageUrl).Where(u => u.Length > 0).Distinct()], cancellationToken);

        var progress = new List<GuidedProgressDto>();
        foreach (var group in answers.GroupBy(a => (a.PageUrl, a.Test)))
        {
            if (GuidedTestCatalog.Current.Find(group.Key.Test) is not { } test)
            {
                continue;
            }

            var evaluation = GuidedEvaluation.Evaluate(test, Latest(group), inventories.GetValueOrDefault(group.Key.PageUrl)?.Data);
            progress.Add(new GuidedProgressDto(
                group.Key.PageUrl, test.Id, evaluation.Answered, evaluation.Total, evaluation.Complete,
                evaluation.Criteria.Count(c => c.Value == AuditOutcome.Fail)));
        }

        return Results.Ok(new GuidedOverviewDto(
            audit.WcagVersion,
            audit.WcagLevel,
            audit.LockedAt,
            [.. GuidedTestCatalog.Current.Tests.Select(t => new GuidedTestInfoDto(t.Id, t.Steps.Count, t.Criteria))],
            pages,
            progress));
    }

    private static async Task<IResult> Test(
        Guid id, Guid auditId, string test, string? page, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var audit = await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || GuidedTestCatalog.Current.Find(test) is not { } found)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var pageUrl = await SamplePageAsync(db, auditId, page, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        return Results.Ok(await LoadAsync(db, audit, found, pageUrl, CriterionDto.Language(lang), cancellationToken));
    }

    private static async Task<IResult> Answer(
        Guid id,
        Guid auditId,
        string test,
        string? lang,
        GuidedAnswerRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || GuidedTestCatalog.Current.Find(test) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var errors = new Dictionary<string, string[]>();
        var step = found.Step(request.Step ?? string.Empty);
        if (step is null)
        {
            errors["step"] = ["Choose a step of the test."];
        }

        var item = request.Item?.Trim() ?? string.Empty;
        if (item.Length > 0 && step is not null && step.List is null)
        {
            errors["item"] = ["This step does not list items."];
        }
        else if (item.Length > AuditGuidedAnswer.ItemMaxLength)
        {
            errors["item"] = [$"Use at most {AuditGuidedAnswer.ItemMaxLength} characters."];
        }

        if (request.Answer is { } given && !Enum.IsDefined(given))
        {
            errors["answer"] = ["Choose yes, no or notApplicable."];
        }
        else if (request.Answer == GuidedAnswer.NotApplicable && step?.Kind == GuidedStepKind.Precondition && item.Length == 0)
        {
            errors["answer"] = ["Answer yes or no."];
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > AuditGuidedAnswer.NoteMaxLength)
        {
            errors["note"] = [$"Use at most {AuditGuidedAnswer.NoteMaxLength} characters."];
        }

        var pageUrl = await SamplePageAsync(db, auditId, request.PageUrl, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var stored = await db.AuditGuidedAnswers
            .Where(a => a.AuditId == auditId && a.Test == found.Id && a.Step == step!.Id && a.PageUrl == pageUrl && a.Item == item)
            .OrderByDescending(a => a.UpdatedAt)
            .ToListAsync(cancellationToken);
        var now = time.GetUtcNow();
        if (request.Answer is not { } answer)
        {
            db.AuditGuidedAnswers.RemoveRange(stored);
        }
        else
        {
            // Two answers saved at once can leave two rows; the latest is kept.
            db.AuditGuidedAnswers.RemoveRange(stored.Skip(1));
            var row = stored.FirstOrDefault();
            if (row is null)
            {
                row = new AuditGuidedAnswer { AuditId = auditId, Test = found.Id, PageUrl = pageUrl, Step = step!.Id, Item = item };
                db.AuditGuidedAnswers.Add(row);
            }

            row.Answer = answer;
            row.Note = note;
            row.UpdatedBy = Guid.TryParse(users.GetUserId(context.User), out var userId) ? userId : null;
            row.UpdatedAt = now;
        }

        audit.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await LoadAsync(db, audit, found, pageUrl, CriterionDto.Language(lang), cancellationToken));
    }

    private static async Task<IResult> Apply(
        Guid id,
        Guid auditId,
        string test,
        string? lang,
        GuidedApplyRequest request,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        HttpContext context,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var audit = await db.Audits.FirstOrDefaultAsync(a => a.Id == auditId && a.ProjectId == id, cancellationToken);
        if (audit is null || GuidedTestCatalog.Current.Find(test) is not { } found)
        {
            return Results.NotFound();
        }

        if (audit.Locked)
        {
            return AuditChecklistEndpoints.LockedProblem();
        }

        var errors = new Dictionary<string, string[]>();
        var pageUrl = await SamplePageAsync(db, auditId, request.PageUrl, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var combined = await CombinedAsync(db, audit, pageUrl, cancellationToken);
        var resultPage = pageUrl.Length == 0 ? null : pageUrl;
        var stored = await db.AuditResults
            .Where(r => r.AuditId == auditId && r.PageUrl == resultPage)
            .ToDictionaryAsync(r => r.Criterion, cancellationToken);
        var now = time.GetUtcNow();
        var userId = Guid.TryParse(users.GetUserId(context.User), out var parsed) ? parsed : (Guid?)null;
        var applied = new List<GuidedAppliedDto>();
        foreach (var number in found.Criteria)
        {
            var outcome = combined.Outcomes.GetValueOrDefault(number, AuditOutcome.NotChecked);
            if (outcome == AuditOutcome.NotChecked || !InAudit(audit, number))
            {
                continue;
            }

            stored.TryGetValue(number, out var result);
            if (result?.Outcome == outcome)
            {
                continue;
            }

            if (result is null)
            {
                result = new AuditResult { AuditId = auditId, Criterion = number, PageUrl = resultPage };
                db.AuditResults.Add(result);
            }

            result.Outcome = outcome;
            result.Version++;
            result.UpdatedBy = userId;
            result.UpdatedAt = now;
            await AuditWorkspaceEndpoints.ResultsChangedAsync(db, auditId, number, cancellationToken);
            db.AuditResultChanges.Add(new AuditResultChange
            {
                AuditId = auditId,
                Criterion = number,
                PageUrl = resultPage,
                Outcome = outcome,
                NoteChanged = false,
                UserId = userId,
                ChangedAt = now,
            });
            applied.Add(new GuidedAppliedDto(number, outcome));
        }

        if (applied.Count > 0)
        {
            audit.UpdatedAt = now;
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(new GuidedApplyDto(applied, await LoadAsync(db, audit, found, pageUrl, CriterionDto.Language(lang), cancellationToken)));
    }

    private static async Task<GuidedTestDto> LoadAsync(
        EqlioDbContext db, Audit audit, GuidedTest test, string pageUrl, string language, CancellationToken cancellationToken)
    {
        var combined = await CombinedAsync(db, audit, pageUrl, cancellationToken);
        var answers = combined.Answers.Where(a => a.Test == test.Id).ToList();
        var evaluation = GuidedEvaluation.Evaluate(test, answers, combined.Inventory?.Data);

        var title = pageUrl.Length == 0
            ? null
            : await db.AuditSamplePages.AsNoTracking()
                .Where(p => p.AuditId == audit.Id && p.Url == pageUrl)
                .Select(p => p.Title)
                .FirstOrDefaultAsync(cancellationToken);
        var resultPage = pageUrl.Length == 0 ? null : pageUrl;
        var checklist = await db.AuditResults.AsNoTracking()
            .Where(r => r.AuditId == audit.Id && r.PageUrl == resultPage)
            .ToDictionaryAsync(r => r.Criterion, r => r.Outcome, cancellationToken);

        var steps = test.Steps.Select(step =>
        {
            var own = answers.FirstOrDefault(a => a.Step == step.Id && a.Item.Length == 0);
            var items = answers.Where(a => a.Step == step.Id && a.Item.Length > 0)
                .Select(a => new GuidedItemAnswerDto(a.Item, a.Answer, a.Note))
                .ToList();
            return new GuidedStepDto(step.Id, evaluation.Steps[step.Id], own?.Answer, own?.Note, own?.UpdatedAt, items);
        }).ToList();

        var criteria = test.Criteria.Select(number =>
        {
            var criterion = WcagCatalog.Find(number)!;
            return new GuidedCriterionDto(
                number,
                criterion.Name(language),
                criterion.Level,
                InAudit(audit, number),
                evaluation.Criteria[number],
                combined.Outcomes.GetValueOrDefault(number, AuditOutcome.NotChecked),
                checklist.GetValueOrDefault(number, AuditOutcome.NotChecked));
        }).ToList();

        var inventory = combined.Inventory is { } found
            ? new GuidedInventoryDto(found.ScanId, found.ScanCreatedAt, found.Url, found.Data)
            : null;

        return new GuidedTestDto(
            test.Id, pageUrl, title, audit.LockedAt, evaluation.Answered, evaluation.Total, evaluation.NextStep, evaluation.Complete,
            steps, criteria, inventory);
    }

    private sealed record Combined(
        List<AuditGuidedAnswer> Answers, FoundInventory? Inventory, IReadOnlyDictionary<string, AuditOutcome> Outcomes);

    /// <summary>The answers of every guided test on the page, and the result per criterion they add up to.</summary>
    private static async Task<Combined> CombinedAsync(EqlioDbContext db, Audit audit, string pageUrl, CancellationToken cancellationToken)
    {
        var answers = Latest(await db.AuditGuidedAnswers.AsNoTracking()
            .Where(a => a.AuditId == audit.Id && a.PageUrl == pageUrl)
            .ToListAsync(cancellationToken));
        var inventory = pageUrl.Length == 0
            ? null
            : (await InventoriesAsync(db, audit, [pageUrl], cancellationToken)).GetValueOrDefault(pageUrl);

        var outcomes = new Dictionary<string, List<AuditOutcome>>(StringComparer.Ordinal);
        foreach (var test in GuidedTestCatalog.Current.Tests)
        {
            var evaluation = GuidedEvaluation.Evaluate(test, [.. answers.Where(a => a.Test == test.Id)], inventory?.Data);
            foreach (var (number, outcome) in evaluation.Criteria)
            {
                if (!outcomes.TryGetValue(number, out var list))
                {
                    outcomes[number] = list = [];
                }

                list.Add(outcome);
            }
        }

        return new Combined(
            answers,
            inventory,
            outcomes.ToDictionary(o => o.Key, o => GuidedEvaluation.Combine(o.Value), StringComparer.Ordinal));
    }

    /// <summary>One answer per step and item: the latest, should two have been saved at once.</summary>
    private static List<AuditGuidedAnswer> Latest(IEnumerable<AuditGuidedAnswer> answers) =>
        [.. answers.GroupBy(a => (a.Test, a.PageUrl, a.Step, a.Item)).Select(g => g.OrderByDescending(a => a.UpdatedAt).First())];

    internal sealed record FoundInventory(Guid ScanId, DateTimeOffset ScanCreatedAt, string Url, PageInventory Data);

    /// <summary>
    /// The latest scanned contents of each page: from the scan the sample was drawn from when it has the page, otherwise
    /// from the project's latest finished scan that has it.
    /// </summary>
    internal static async Task<Dictionary<string, FoundInventory>> InventoriesAsync(
        EqlioDbContext db, Audit audit, IReadOnlyCollection<string> urls, CancellationToken cancellationToken)
    {
        if (urls.Count == 0)
        {
            return [];
        }

        var sampleScan = audit.SampleScanId ?? Guid.Empty;
        var rows = await (
                from page in db.ScanPages
                join inventory in db.ScanPageInventories on page.Id equals inventory.PageId
                join scan in db.Scans on page.ScanId equals scan.Id
                where scan.ProjectId == audit.ProjectId && scan.Status != ScanStatus.Pending && scan.Status != ScanStatus.Running &&
                      (urls.Contains(page.Url) || (page.FinalUrl != null && urls.Contains(page.FinalUrl)))
                select new { ScanId = scan.Id, scan.CreatedAt, page.Url, page.FinalUrl, PageId = page.Id })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var chosen = new Dictionary<string, (Guid ScanId, DateTimeOffset CreatedAt, string Url, long PageId)>(StringComparer.Ordinal);
        foreach (var url in urls)
        {
            var best = rows
                .Where(r => r.Url == url || r.FinalUrl == url)
                .OrderByDescending(r => r.ScanId == sampleScan)
                .ThenByDescending(r => r.CreatedAt)
                .FirstOrDefault();
            if (best is not null)
            {
                chosen[url] = (best.ScanId, best.CreatedAt, best.FinalUrl ?? best.Url, best.PageId);
            }
        }

        var ids = chosen.Values.Select(c => c.PageId).ToList();
        var data = await db.ScanPageInventories.AsNoTracking()
            .Where(i => ids.Contains(i.PageId))
            .ToDictionaryAsync(i => i.PageId, i => i.Data, cancellationToken);
        return chosen
            .Where(c => data.ContainsKey(c.Value.PageId))
            .ToDictionary(
                c => c.Key,
                c => new FoundInventory(c.Value.ScanId, c.Value.CreatedAt, c.Value.Url, data[c.Value.PageId]),
                StringComparer.Ordinal);
    }

    private static bool InAudit(Audit audit, string number) => AuditCriteria.Find(audit, number) is not null;

    /// <summary>The sample page a request names, normalised; empty for the whole site. An error if it is not in the sample.</summary>
    private static async Task<string> SamplePageAsync(
        EqlioDbContext db, Guid auditId, string? pageUrl, Dictionary<string, string[]> errors, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pageUrl))
        {
            return string.Empty;
        }

        if (ScanUrl.TryNormalize(pageUrl, out var url) &&
            await db.AuditSamplePages.AnyAsync(p => p.AuditId == auditId && p.Url == url, cancellationToken))
        {
            return url;
        }

        errors["pageUrl"] = ["Choose a page of the audit's sample."];
        return string.Empty;
    }
}

/// <param name="PageUrl">A page of the sample; left out or empty, the whole site.</param>
/// <param name="Step">The step's id.</param>
/// <param name="Item">For an answer about one item the step lists, its selector; left out for the step itself.</param>
/// <param name="Answer">yes, no or notApplicable (a precondition takes yes or no); left out, the answer is removed.</param>
public record GuidedAnswerRequest(string? PageUrl, string? Step, string? Item, GuidedAnswer? Answer, string? Note);

/// <param name="PageUrl">A page of the sample; left out or empty, the results for the whole criterion.</param>
public record GuidedApplyRequest(string? PageUrl);

public record GuidedTestInfoDto(string Id, int Steps, IReadOnlyList<string> Criteria);

public record GuidedPageDto(string Url, string? Title, SamplePageType PageType);

/// <param name="PageUrl">Empty for the whole site.</param>
/// <param name="Failed">Criteria the test's answers fail.</param>
public record GuidedProgressDto(string PageUrl, string Test, int Answered, int Total, bool Complete, int Failed);

public record GuidedOverviewDto(
    string WcagVersion,
    string WcagLevel,
    DateTimeOffset? LockedAt,
    IReadOnlyList<GuidedTestInfoDto> Tests,
    IReadOnlyList<GuidedPageDto> Pages,
    IReadOnlyList<GuidedProgressDto> Progress);

public record GuidedItemAnswerDto(string Item, GuidedAnswer Answer, string? Note);

public record GuidedStepDto(
    string Id,
    GuidedStepStatus Status,
    GuidedAnswer? Answer,
    string? Note,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<GuidedItemAnswerDto> Items);

/// <param name="InAudit">Whether the audit's standard includes the criterion; results of others are not recorded.</param>
/// <param name="Outcome">What this test's answers add up to.</param>
/// <param name="Combined">What every guided test on the page adds up to; this is what is recorded.</param>
/// <param name="Checklist">The result now in the checklist for the page.</param>
public record GuidedCriterionDto(
    string Number,
    string Name,
    string Level,
    bool InAudit,
    AuditOutcome Outcome,
    AuditOutcome Combined,
    AuditOutcome Checklist);

/// <param name="Url">The scanned page's address.</param>
public record GuidedInventoryDto(Guid ScanId, DateTimeOffset ScanCreatedAt, string Url, PageInventory Data);

public record GuidedTestDto(
    string Test,
    string PageUrl,
    string? PageTitle,
    DateTimeOffset? LockedAt,
    int Answered,
    int Total,
    string? NextStep,
    bool Complete,
    IReadOnlyList<GuidedStepDto> Steps,
    IReadOnlyList<GuidedCriterionDto> Criteria,
    GuidedInventoryDto? Inventory);

public record GuidedApplyDto(IReadOnlyList<GuidedAppliedDto> Applied, GuidedTestDto Test);

public record GuidedAppliedDto(string Criterion, AuditOutcome Outcome);
