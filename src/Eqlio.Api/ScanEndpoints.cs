using System.Linq.Expressions;
using Eqlio.Api.Accounts;
using Eqlio.Api.Teams;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Retention;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

public static class ScanEndpoints
{
    /// <summary>Scans are read and cancelled here; they are started under a project (see the project endpoints).</summary>
    public static void MapScanEndpoints(this RouteGroupBuilder api)
    {
        var scans = api.MapGroup("/scans").WithTags("Scans");

        scans.MapGet("/", List)
            .WithSummary("The 50 most recent scans of all projects")
            .Produces<IReadOnlyList<ScanSummary>>();
        scans.MapGet("/{id:guid}", Show)
            .WithSummary("One scan with its screen sizes, counts and what changed since the scan before; its pages and findings are listed in pages")
            .WithQuery(("lang", "Language of the success criterion names in the changes: en, tr, de, fr, es, it, nl, pt or pl"))
            .Produces<ScanDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/pages", Pages)
            .WithSummary("The scan's pages in visiting order, in pages")
            .Produces<ScanPageListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/pages/{pageId:long}", ShowPage)
            .WithSummary("One page of the scan")
            .Produces<ScanPageDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/findings", Findings)
            .WithSummary("The scan's findings, one per element and page, filtered and in pages")
            .Produces<ScanFindingListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/rule-groups", RuleGroups)
            .WithSummary("The scan's findings counted by rule, filtered")
            .Produces<ScanRuleGroupListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapPost("/{id:guid}/cancel", Cancel)
            .WithSummary("Stop a waiting or running scan")
            .Produces<ScanSummary>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        scans.MapDelete("/{id:guid}", Delete).RequireRole(UserRole.Admin)
            .WithSummary("Delete a scan with its pages, findings, reports and screenshots; issues and their history stay")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        scans.MapGet("/{id:guid}/issues/{issueId:long}/screenshot", IssueScreenshot)
            .WithSummary("The framed screenshot of an issue's element")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/issues/{issueId:long}/screenshot/before", IssueBeforeScreenshot)
            .WithSummary("For a finding of a layout check, the framed screenshot of its element before the page was changed")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/pages/{pageId:long}/screenshot", PageScreenshot)
            .WithSummary("The whole-page screenshot of a page")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/pages/{pageId:long}/keyboard", Keyboard)
            .WithSummary("The keyboard walk of a page: the elements Tab reached, in order, and what was seen at each one")
            .Produces<ScanPageKeyboardDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/pages/{pageId:long}/keyboard/screenshot", KeyboardScreenshot)
            .WithSummary("The page screenshot the keyboard walk's stops are placed on")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
        scans.MapGet("/{id:guid}/flow-steps/{position:int}/screenshot", FlowStepScreenshot)
            .WithSummary("The screenshot taken when a step of the scan's flows failed, with password fields and secrets masked")
            .Produces(StatusCodes.Status200OK, contentType: EvidenceStore.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The screenshot of a failed flow step, by its place in <see cref="Scan.FlowSteps"/>.</summary>
    private static async Task<IResult> FlowStepScreenshot(
        Guid id, int position, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var steps = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.Id == id)
            .Select(scan => scan.FlowSteps)
            .FirstOrDefaultAsync(cancellationToken);
        var path = steps is not null && position >= 0 && position < steps.Count ? steps[position].ScreenshotPath : null;
        return Screenshot(evidence, path);
    }

    /// <summary>
    /// Deletes a scan with its pages, findings, reports and screenshots. A running scan stops when its worker notices.
    /// The scan of a completed or locked audit's sample is evidence of the audit and cannot be deleted.
    /// </summary>
    private static async Task<IResult> Delete(
        Guid id, HttpContext context, EqlioDbContext db, EvidenceStore evidence, TimeProvider time, CancellationToken cancellationToken)
    {
        var projectId = await db.Scans.Where(scan => scan.Id == id).Select(scan => (Guid?)scan.ProjectId).FirstOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return Results.NotFound();
        }

        if (await DataCleanup.LockedAuditScans(db).AnyAsync(scan => scan == id, cancellationToken))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The scan belongs to a completed audit.",
                detail: "A completed or locked audit's sample was drawn from this scan, so its results are kept as evidence.");
        }

        if (await DataCleanup.DeleteScanAsync(db, evidence, id, cancellationToken) is not { } counts)
        {
            return Results.NotFound();
        }

        await DataCleanup.RecordAsync(db, CleanupKind.Scan, projectId, context.User.UserId(), time.GetUtcNow(), counts, cancellationToken);
        db.ChangeTracker.Clear();
        db.Record(context, SecurityEventKind.ScanDeleted, projectId: projectId, recordType: "scan", recordId: id.ToString(),
            changes: (Eqlio.Core.AuditLog.AuditChanges.Snapshot(new { counts.Pages, counts.Findings, counts.Reports, counts.Files }), null));
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    /// <summary>The framed screenshot of an issue's element.</summary>
    private static async Task<IResult> IssueScreenshot(
        Guid id, long issueId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.ScanIssues
            .AsNoTracking()
            .Where(issue => issue.Id == issueId && issue.ScanId == id)
            .Select(issue => issue.ScreenshotPath)
            .FirstOrDefaultAsync(cancellationToken);
        return Screenshot(evidence, path);
    }

    /// <summary>The screenshot of an issue's element before the page was changed, for findings of the layout checks.</summary>
    private static async Task<IResult> IssueBeforeScreenshot(
        Guid id, long issueId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.ScanIssues
            .AsNoTracking()
            .Where(issue => issue.Id == issueId && issue.ScanId == id)
            .Select(issue => issue.BeforeScreenshotPath)
            .FirstOrDefaultAsync(cancellationToken);
        return Screenshot(evidence, path);
    }

    /// <summary>The screenshot of a whole page, when the scan took one.</summary>
    private static async Task<IResult> PageScreenshot(
        Guid id, long pageId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.ScanPages
            .AsNoTracking()
            .Where(page => page.Id == pageId && page.ScanId == id)
            .Select(page => page.ScreenshotPath)
            .FirstOrDefaultAsync(cancellationToken);
        return Screenshot(evidence, path);
    }

    /// <summary>The keyboard walk of a page, when keyboard checks ran on it.</summary>
    private static async Task<IResult> Keyboard(Guid id, long pageId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var item = await db.ScanPageKeyboards
            .AsNoTracking()
            .Where(k => k.PageId == pageId && db.ScanPages.Any(p => p.Id == pageId && p.ScanId == id))
            .Select(k => new { k.Data, HasScreenshot = k.ScreenshotPath != null })
            .FirstOrDefaultAsync(cancellationToken);
        if (item is null)
        {
            return Results.NotFound();
        }

        var page = await db.ScanPages
            .AsNoTracking()
            .Where(p => p.Id == pageId)
            .Select(p => new { p.Url, p.FinalUrl, p.Title, Viewport = p.Viewports.Length > 0 ? p.Viewports[0] : null })
            .SingleAsync(cancellationToken);
        return Results.Ok(new ScanPageKeyboardDto(pageId, page.Url, page.FinalUrl, page.Title, page.Viewport, item.HasScreenshot, item.Data));
    }

    private static async Task<IResult> KeyboardScreenshot(
        Guid id, long pageId, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.ScanPageKeyboards
            .AsNoTracking()
            .Where(k => k.PageId == pageId && db.ScanPages.Any(p => p.Id == pageId && p.ScanId == id))
            .Select(k => k.ScreenshotPath)
            .FirstOrDefaultAsync(cancellationToken);
        return Screenshot(evidence, path);
    }

    private static IResult Screenshot(EvidenceStore evidence, string? path)
    {
        if (evidence.Resolve(path) is not { } file || !File.Exists(file))
        {
            return Results.NotFound();
        }

        // Screenshots never change once stored; they are private to signed-in users.
        return new PrivateCache(Results.File(file, EvidenceStore.ContentType, lastModified: File.GetLastWriteTimeUtc(file)));
    }

    /// <summary>Lets the browser keep a screenshot for a day, but never a shared cache.</summary>
    private sealed class PrivateCache(IResult inner) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.Headers.CacheControl = "private, max-age=86400";
            httpContext.Response.Headers.XContentTypeOptions = "nosniff";
            return inner.ExecuteAsync(httpContext);
        }
    }

    private static async Task<IResult> List(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var access = await context.ProjectAccessAsync();
        var scans = db.Scans.AsQueryable();
        if (!access.SeesAll)
        {
            var visible = access.ProjectIds(db);
            scans = scans.Where(scan => visible.Contains(scan.ProjectId));
        }

        var rows = await scans
            .AsNoTracking()
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(ScanRow.Projection)
            .ToListAsync(cancellationToken);

        var scores = await ScoreQuery.ForScansAsync(db, [.. rows.Select(row => row.Scan.Id)], cancellationToken);
        return Results.Ok(rows.Select(row => row.ToSummary(scores[row.Scan.Id])));
    }

    /// <summary>One scan with its screen sizes and the number of pages checked.</summary>
    private static async Task<IResult> Show(Guid id, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var row = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.Id == id)
            .Select(ScanRow.Projection)
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return Results.NotFound();
        }

        var checkedPages = await db.ScanPages.CountAsync(page => page.ScanId == id && page.Status == ScanPageStatus.Completed, cancellationToken);
        var viewports = ProjectRules.OrderViewports(row.Scan.Settings.Viewports);
        var scores = await ScoreQuery.ForScansAsync(db, [id], cancellationToken);
        var comparison = await IssueEndpoints.ComparisonAsync(
            db, id, null, IssueEndpoints.DetailChangeCount, CriterionDto.Language(lang), cancellationToken);
        return Results.Ok(new ScanDetail(
            row.ToSummary(scores[id]),
            row.Scan.EngineVersion,
            row.Scan.Mode == ScanMode.Flow ? [viewports[0]] : viewports,
            checkedPages,
            comparison,
            row.Scan.FlowSteps?.Select((step, position) => FlowStepResultDto.From(step, position)).ToList(),
            await db.ScanDocuments.CountAsync(document => document.ScanId == id, cancellationToken),
            await MediaEndpoints.CountAsync(db, id, cancellationToken),
            await db.ScanLinks.CountAsync(link => link.ScanId == id, cancellationToken),
            await db.ScanLinks.CountAsync(link => link.ScanId == id && link.Status == Eqlio.Core.Links.LinkStatus.Broken, cancellationToken),
            await ModesAsync(db, id, row.Scan, cancellationToken)));
    }

    /// <summary>The scan's extra modes with the pages skipped in each; null for none, or for a flow scan, which checks none.</summary>
    private static async Task<IReadOnlyList<ScanModeDto>?> ModesAsync(EqlioDbContext db, Guid id, Scan scan, CancellationToken cancellationToken)
    {
        var modes = ProjectRules.OrderModes(scan.Settings.Modes).Where(m => m != ProjectRules.DefaultMode).ToList();
        if (modes.Count == 0 || scan.Mode == ScanMode.Flow)
        {
            return null;
        }

        var list = new List<ScanModeDto>();
        foreach (var mode in modes)
        {
            list.Add(new ScanModeDto(mode, await db.ScanPages.CountAsync(
                page => page.ScanId == id && page.SkippedModes != null && page.SkippedModes.Contains(mode), cancellationToken)));
        }

        return list;
    }

    /// <summary>One page of the scan's pages, in the order they were visited.</summary>
    /// <param name="page">Page number of the list, from 1.</param>
    /// <param name="pageSize">Pages per list page, from 1 to 200 (default 50).</param>
    /// <param name="viewport">A screen size: each page's issue count then counts only the elements that failed at it.</param>
    private static async Task<IResult> Pages(
        Guid id, int? page, int? pageSize, string? viewport, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var (number, size) = Paging(page, pageSize, errors);
        CheckViewport(viewport, errors);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await db.Scans.AnyAsync(scan => scan.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var pages = db.ScanPages.AsNoTracking().Where(p => p.ScanId == id);
        var total = await pages.CountAsync(cancellationToken);
        var items = await pages
            .OrderBy(p => p.Sequence)
            .ThenBy(p => p.Id)
            .Skip((number - 1) * size)
            .Take(size)
            .Select(PageProjection(viewport))
            .ToListAsync(cancellationToken);

        return Results.Ok(new ScanPageListDto(items, total, number, size));
    }

    /// <summary>One page of the scan, as in the list of its pages.</summary>
    /// <param name="viewport">A screen size: the page's issue count then counts only the elements that failed at it.</param>
    private static async Task<IResult> ShowPage(
        Guid id, long pageId, string? viewport, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        CheckViewport(viewport, errors);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var item = await db.ScanPages
            .AsNoTracking()
            .Where(p => p.ScanId == id && p.Id == pageId)
            .Select(PageProjection(viewport))
            .FirstOrDefaultAsync(cancellationToken);
        return item is null ? Results.NotFound() : Results.Ok(item);
    }

    private static Expression<Func<ScanPage, ScanPageDto>> PageProjection(string? viewport) => p => new ScanPageDto(
        p.Id,
        p.Url,
        p.FinalUrl,
        p.Status,
        p.Reason,
        p.HttpStatus,
        p.Title,
        p.Error,
        p.Problem,
        p.ViewportProblems,
        p.Depth,
        p.Viewports,
        p.Issues.Count(issue => issue.Kind == ScanIssueKind.Violation && (viewport == null || issue.Viewports.Contains(viewport))),
        p.ScreenshotPath != null,
        p.State,
        p.Keyboard != null,
        p.SkippedModes);

    /// <summary>One page of the scan's findings, in the order they were found.</summary>
    /// <param name="rule">A rule id: only the elements that failed it.</param>
    /// <param name="pageId">A page of the scan (see <c>GET /api/scans/{id}/pages</c>): only the elements on it.</param>
    /// <param name="viewport">A screen size: only the elements found at it.</param>
    /// <param name="kind"><c>violation</c> or <c>needsReview</c>; both when left out.</param>
    /// <param name="mode">A mode (<c>default</c>, <c>dark</c>, <c>reduced-motion</c>, <c>forced-colors</c>): only the elements found in it.</param>
    /// <param name="page">Page number of the list, from 1.</param>
    /// <param name="pageSize">Findings per list page, from 1 to 200 (default 50).</param>
    /// <param name="lang">The language of the success criterion names: <c>en</c> (default), <c>tr</c>, <c>de</c> or <c>fr</c>.</param>
    private static async Task<IResult> Findings(
        Guid id, string? rule, long? pageId, string? viewport, string? kind, int? page, int? pageSize, string? lang,
        EqlioDbContext db, CancellationToken cancellationToken, string? mode = null)
    {
        var errors = new Dictionary<string, string[]>();
        var (number, size) = Paging(page, pageSize, errors);
        if (!TryFilter(db, id, rule, pageId, viewport, kind, errors, out var scope, mode))
        {
            return Results.ValidationProblem(errors);
        }

        if (!await db.Scans.AnyAsync(scan => scan.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var total = await scope.CountAsync(cancellationToken);
        var rows = await Project(db, scope.OrderBy(issue => issue.Id).Skip((number - 1) * size).Take(size)).ToListAsync(cancellationToken);
        var language = CriterionDto.Language(lang);
        return Results.Ok(new ScanFindingListDto([.. rows.Select(row => row.ToDto(language))], total, number, size));
    }

    /// <summary>The scan's findings counted by rule, most severe first.</summary>
    /// <param name="pageId">A page of the scan: only the elements on it are counted.</param>
    /// <param name="viewport">A screen size: only the elements found at it are counted.</param>
    /// <param name="kind"><c>violation</c> or <c>needsReview</c>; both when left out.</param>
    /// <param name="mode">A mode: only the elements found in it are counted.</param>
    /// <param name="lang">The language of the success criterion names: <c>en</c> (default), <c>tr</c>, <c>de</c> or <c>fr</c>.</param>
    private static async Task<IResult> RuleGroups(
        Guid id, long? pageId, string? viewport, string? kind, string? lang, EqlioDbContext db, CancellationToken cancellationToken,
        string? mode = null)
    {
        var errors = new Dictionary<string, string[]>();
        if (!TryFilter(db, id, null, pageId, null, kind, errors, out var unsized, mode) || !CheckViewport(viewport, errors) ||
            !TryFilter(db, id, null, pageId, viewport, kind, errors, out var unmoded))
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.Scans.AsNoTracking().Where(scan => scan.Id == id).Select(scan => scan.Settings).FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return Results.NotFound();
        }

        // The counts at each screen size leave the screen size filter out, so a client can offer every size with its count.
        var viewports = new List<ScanViewportCountDto>();
        var rulesAt = new Dictionary<string, HashSet<string>>();
        foreach (var size in ProjectRules.OrderViewports(settings.Viewports))
        {
            var counts = await unsized
                .Where(issue => issue.Viewports.Contains(size))
                .GroupBy(issue => issue.RuleId)
                .Select(g => new { Rule = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);
            viewports.Add(new ScanViewportCountDto(size, counts.Sum(c => c.Count)));
            rulesAt[size] = [.. counts.Select(c => c.Rule)];
        }

        // Likewise for the modes, when the scan checked any besides the default.
        var modes = new List<ScanModeCountDto>();
        if (settings.Modes.Count > 0)
        {
            foreach (var each in ProjectRules.OrderModes([ProjectRules.DefaultMode, .. settings.Modes]))
            {
                modes.Add(new ScanModeCountDto(each, await unmoded.CountAsync(issue => issue.Modes.Contains(each), cancellationToken)));
            }
        }

        var anyViewport = await unsized.CountAsync(cancellationToken);
        var scope = viewport is null ? unsized : unsized.Where(issue => issue.Viewports.Contains(viewport));
        var groups = await scope
            .GroupBy(issue => issue.RuleId)
            .Select(g => new
            {
                Rule = g.Key,
                Elements = g.Count(),
                Pages = g.Where(issue => issue.PageId != null).Select(issue => issue.PageId).Distinct().Count(),
                First = g.Min(issue => issue.Id),
            })
            .ToListAsync(cancellationToken);

        // Each rule is described by its first finding.
        var firstIds = groups.Select(g => g.First).ToList();
        var language = CriterionDto.Language(lang);
        var first = (await Project(db, db.ScanIssues.AsNoTracking().Where(issue => firstIds.Contains(issue.Id))).ToListAsync(cancellationToken))
            .ToDictionary(row => row.Id, row => row.ToDto(language));

        var items = groups
            .Select(g =>
            {
                var rule = first[g.First];
                return new ScanRuleGroupDto(
                    g.Rule,
                    rule.Impact,
                    rule.Help,
                    rule.Description,
                    rule.HelpUrl,
                    rule.BestPractice,
                    rule.Criteria,
                    [.. viewports.Select(v => v.Viewport).Where(v => rulesAt[v].Contains(g.Rule) && (viewport is null || v == viewport))],
                    g.Elements,
                    g.Pages);
            })
            .Select((g, index) => (Group: g, First: groups[index].First))
            .OrderBy(g => ImpactRank(g.Group.Impact))
            .ThenBy(g => g.First)
            .Select(g => g.Group)
            .ToList();

        return Results.Ok(new ScanRuleGroupListDto(
            items, items.Sum(g => g.ElementCount), anyViewport, viewports, modes.Count > 0 ? modes : null, await unmoded.CountAsync(cancellationToken)));
    }

    private static int ImpactRank(string impact)
    {
        var rank = IssueQuery.ImpactOrder.ToList().IndexOf(impact);
        return rank < 0 ? IssueQuery.ImpactOrder.Count : rank;
    }

    private static (int Page, int Size) Paging(int? page, int? pageSize, Dictionary<string, string[]> errors)
    {
        var number = page ?? 1;
        var size = pageSize ?? IssueQuery.DefaultPageSize;
        if (number < 1)
        {
            errors["page"] = ["Enter a whole number from 1."];
        }

        if (size is < 1 or > IssueQuery.MaxPageSize)
        {
            errors["pageSize"] = [$"Enter a whole number from 1 to {IssueQuery.MaxPageSize}."];
        }

        return (number, size);
    }

    private static bool CheckMode(string? mode, Dictionary<string, string[]> errors)
    {
        if (mode is not null && !ProjectRules.Modes.Contains(mode))
        {
            errors["mode"] = [$"Use {string.Join(", ", ProjectRules.Modes)}."];
            return false;
        }

        return true;
    }

    private static bool CheckViewport(string? viewport, Dictionary<string, string[]> errors)
    {
        if (viewport is not null && !ProjectRules.Viewports.Contains(viewport))
        {
            errors["viewport"] = [$"Use {string.Join(" or ", ProjectRules.Viewports)}."];
            return false;
        }

        return true;
    }

    /// <summary>The scan's findings the filters ask for; false with <paramref name="errors"/> when a filter is not valid.</summary>
    private static bool TryFilter(
        EqlioDbContext db, Guid id, string? rule, long? pageId, string? viewport, string? kind, Dictionary<string, string[]> errors,
        out IQueryable<ScanIssue> scope, string? mode = null)
    {
        scope = db.ScanIssues.AsNoTracking().Where(issue => issue.ScanId == id);
        CheckViewport(viewport, errors);
        CheckMode(mode, errors);

        ScanIssueKind? kindValue = null;
        if (kind is "violation" or "needsReview")
        {
            kindValue = kind == "violation" ? ScanIssueKind.Violation : ScanIssueKind.NeedsReview;
        }
        else if (kind is not null)
        {
            errors["kind"] = ["Use violation or needsReview."];
        }

        if (rule is { Length: > 128 })
        {
            errors["rule"] = ["Enter at most 128 characters."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        if (rule is not null)
        {
            scope = scope.Where(issue => issue.RuleId == rule);
        }

        if (pageId is not null)
        {
            scope = scope.Where(issue => issue.PageId == pageId);
        }

        if (viewport is not null)
        {
            scope = scope.Where(issue => issue.Viewports.Contains(viewport));
        }

        if (mode is not null)
        {
            scope = scope.Where(issue => issue.Modes.Contains(mode));
        }

        if (kindValue is { } k)
        {
            scope = scope.Where(issue => issue.Kind == k);
        }

        return true;
    }

    /// <summary>The fields of a finding as stored, with its page's address.</summary>
    private static IQueryable<FindingRow> Project(EqlioDbContext db, IQueryable<ScanIssue> issues) =>
        from issue in issues
        join p in db.ScanPages on issue.PageId equals p.Id into pages
        from p in pages.DefaultIfEmpty()
        select new FindingRow(
            issue.Id,
            issue.PageId,
            p == null ? null : p.Url,
            issue.IssueId,
            issue.Kind,
            issue.RuleId,
            issue.Impact,
            issue.Help,
            issue.Description,
            issue.HelpUrl,
            issue.Tags,
            issue.Viewports,
            issue.Modes,
            issue.Selector,
            issue.Html,
            issue.ScreenshotPath != null,
            issue.ScreenshotSkip,
            issue.BeforeScreenshotPath != null,
            issue.EngineRule == null ? null : issue.EngineRule.Criteria,
            issue.EngineRule == null ? null : issue.EngineRule.BestPractice);

    private sealed record FindingRow(
        long Id,
        long? PageId,
        string? PageUrl,
        long? IssueId,
        ScanIssueKind Kind,
        string RuleId,
        string Impact,
        string Help,
        string? Description,
        string? HelpUrl,
        string[] Tags,
        string[] Viewports,
        string[] Modes,
        string? Selector,
        string? Html,
        bool HasScreenshot,
        ScreenshotSkip? ScreenshotSkip,
        bool HasBeforeScreenshot,
        string[]? Criteria,
        bool? BestPractice)
    {
        public ScanIssueDto ToDto(string language)
        {
            // Findings stored before the rule catalog existed carry the engine's tags instead.
            var numbers = Criteria ?? [.. Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
            return new ScanIssueDto(
                Id,
                PageId,
                PageUrl,
                IssueId,
                Kind,
                RuleId,
                Impact,
                Help,
                Description,
                HelpUrl,
                BestPractice ?? Tags.Contains("best-practice"),
                CriterionDto.For(numbers, language),
                Viewports,
                Selector,
                Html,
                HasScreenshot,
                ScreenshotSkip,
                HasBeforeScreenshot,
                ProjectRules.OrderModes(Modes));
        }
    }

    /// <summary>
    /// Stops a waiting or running scan. A waiting scan stops at once; a running one within a few seconds, keeping
    /// the pages checked so far.
    /// </summary>
    private static async Task<IResult> Cancel(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.AsNoTracking().FirstOrDefaultAsync(scan => scan.Id == id, cancellationToken);
        if (scan is null)
        {
            return Results.NotFound();
        }

        if (scan.IsFinished)
        {
            return Results.Conflict();
        }

        // The worker only claims a scan that has no cancel request, so a waiting scan can be closed here.
        var flagged = await db.Scans
            .Where(s => s.Id == id && (s.Status == ScanStatus.Pending || s.Status == ScanStatus.Running))
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.CancelRequested, true), cancellationToken);
        if (flagged == 0)
        {
            return Results.Conflict();
        }

        var closed = await db.Scans
            .Where(s => s.Id == id && s.Status == ScanStatus.Pending)
            .Select(s => s.Id)
            .AnyAsync(cancellationToken);
        if (closed)
        {
            await ScanStore.FinishStoppedAsync(db, id, ScanStatus.Cancelled, null);
        }

        var row = await db.Scans.AsNoTracking().Where(s => s.Id == id).Select(ScanRow.Projection).FirstAsync(cancellationToken);
        return Results.Accepted($"/api/scans/{id}", row.ToSummary());
    }
}

/// <summary>A scan with its project and counts, read in one query.</summary>
public sealed record ScanRow(Scan Scan, Project Project, int IssueCount, int NeedsReviewCount, int PageCount, int PagesDone)
{
    public static readonly Expression<Func<Scan, ScanRow>> Projection = scan => new ScanRow(
        scan,
        scan.Project!,
        scan.Issues.Count(issue => issue.Kind == ScanIssueKind.Violation),
        scan.Issues.Count(issue => issue.Kind == ScanIssueKind.NeedsReview),
        scan.Pages.Count(page => page.Reason != ScanPageReason.Robots),
        scan.Pages.Count(page => page.Reason != ScanPageReason.Robots &&
                                 page.Status != ScanPageStatus.Queued && page.Status != ScanPageStatus.Running));

    public ScanSummary ToSummary(ScanScore? score = null) =>
        ScanSummary.From(Scan, Project, IssueCount, NeedsReviewCount, PageCount, PagesDone, score);
}

/// <param name="IssueCount">Elements that failed a rule.</param>
/// <param name="NeedsReviewCount">Elements the engine could not decide on, which a person needs to check.</param>
/// <param name="PageCount">Pages found so far that the scan visits (pages left out by robots.txt are not counted).</param>
/// <param name="PagesDone">Of those, the pages that have been visited.</param>
/// <param name="Error">Why the scan failed or was interrupted, in English; kept for older clients.</param>
/// <param name="Problem">Why the scan failed or was interrupted, as a code and values to show in any language; empty for scans that ended before codes were stored.</param>
/// <param name="Score">The accessibility score and the issue counts by severity (see <c>docs/score.md</c>); left out where a list does not carry it.</param>
/// <param name="Trigger"><c>manual</c> when someone started the scan, <c>scheduled</c> when the project's schedule did.</param>
/// <param name="PrunedAt">
/// When the scan's results were removed under a retention rule; empty while they are kept. The counts and score are
/// then those the scan had; only the latest findings of issues not found since, without screenshots, are kept.
/// </param>
public record ScanSummary(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Url,
    ScanMode Mode,
    ScanStatus Status,
    string? PageTitle,
    string? Error,
    ScanProblem? Problem,
    int IssueCount,
    int NeedsReviewCount,
    int PageCount,
    int PagesDone,
    bool LimitReached,
    bool CancelRequested,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    ScanScore? Score = null,
    ScanTrigger Trigger = ScanTrigger.Manual,
    Guid? FlowId = null,
    string? FlowName = null,
    DateTimeOffset? PrunedAt = null)
{
    /// <remarks>For a scan whose results were removed, the counts come from what was kept of it.</remarks>
    public static ScanSummary From(
        Scan scan, Project project, int issueCount, int needsReviewCount, int pageCount, int pagesDone, ScanScore? score = null) =>
        scan.Archive is { } archive && scan.PrunedAt is not null
            ? Of(scan, project, archive.IssueCount, archive.NeedsReviewCount, archive.PageCount, archive.PagesDone, score)
            : Of(scan, project, issueCount, needsReviewCount, pageCount, pagesDone, score);

    private static ScanSummary Of(
        Scan scan, Project project, int issueCount, int needsReviewCount, int pageCount, int pagesDone, ScanScore? score) =>
        new(
            scan.Id,
            project.Id,
            project.Name,
            scan.Url,
            scan.Mode,
            scan.Status,
            scan.PageTitle,
            scan.Error,
            scan.Problem,
            issueCount,
            needsReviewCount,
            pageCount,
            pagesDone,
            scan.LimitReached,
            scan.CancelRequested,
            scan.CreatedAt,
            scan.FinishedAt,
            score,
            scan.Trigger,
            scan.FlowId,
            scan.FlowName,
            scan.PrunedAt);
}

/// <param name="Viewports">The viewports the scan checks each page in, in check order.</param>
/// <param name="CheckedPageCount">Pages checked so far. The pages are listed by <c>GET /api/scans/{id}/pages</c>, the findings by <c>GET /api/scans/{id}/findings</c> and <c>GET /api/scans/{id}/rule-groups</c>.</param>
/// <param name="DocumentCount">Documents found linked from the scan's pages, listed by <c>GET /api/scans/{id}/documents</c>.</param>
/// <param name="LinkCount">Links found on the scan's pages for the broken-link check, listed by <c>GET /api/scans/{id}/links</c>.</param>
/// <param name="BrokenLinkCount">Those of them found broken.</param>
/// <param name="Modes">The extra modes each page is also checked in, with the pages skipped in each; empty for none.</param>
/// <param name="MediaCount">Video, audio and embedded players found on the scan's pages, listed by <c>GET /api/scans/{id}/media</c>.</param>
/// <param name="Comparison">
/// What changed since the project's completed scan before this one, with the counts and up to ten issues of each
/// group (all of them through <c>GET /api/scans/{id}/comparison</c>); empty while the scan is not completed.
/// </param>
public record ScanDetail(
    ScanSummary Summary,
    string? EngineVersion,
    IReadOnlyList<string> Viewports,
    int CheckedPageCount,
    ScanComparisonDto? Comparison = null,
    IReadOnlyList<FlowStepResultDto>? FlowSteps = null,
    int DocumentCount = 0,
    int MediaCount = 0,
    int LinkCount = 0,
    int BrokenLinkCount = 0,
    IReadOnlyList<ScanModeDto>? Modes = null);

/// <summary>An extra mode the scan checks each page in (<c>docs/display-modes.md</c>).</summary>
/// <param name="SkippedPageCount">Checked pages not checked in the mode because they looked the same in it.</param>
public record ScanModeDto(string Mode, int SkippedPageCount);

/// <summary>How one step of the flows a scan ran went.</summary>
/// <param name="Position">The step's place in the scan's list; its screenshot, if any, is at <c>/api/scans/{id}/flow-steps/{position}/screenshot</c>.</param>
/// <param name="Flow"><c>signIn</c> for a step of the project's sign-in flow, <c>journey</c> for the journey's own.</param>
/// <param name="Index">The step's place in its flow, from 0.</param>
/// <param name="Action">The step's action; <c>verify</c> is the check of the session after a sign-in flow is tried.</param>
/// <param name="Description">What the step acts on: an address, an element or a page state; never a typed value.</param>
/// <param name="Problem">Why the step failed.</param>
public record FlowStepResultDto(
    int Position,
    Eqlio.Core.Flows.UserFlowKind Flow,
    int Index,
    string Action,
    string Description,
    Eqlio.Core.Flows.FlowStepStatus Status,
    string? Url,
    int DurationMs,
    ScanProblem? Problem,
    bool HasScreenshot)
{
    public static FlowStepResultDto From(Eqlio.Core.Flows.FlowStepResult step, int position) =>
        new(position, step.Flow, step.Index, step.Action, step.Description, step.Status, step.Url, step.DurationMs, step.Problem, step.ScreenshotPath is not null);
}

/// <summary>One page of a scan's pages.</summary>
/// <param name="Total">The scan's pages, on every page of the list.</param>
public record ScanPageListDto(IReadOnlyList<ScanPageDto> Items, int Total, int Page, int PageSize);

/// <summary>One page of a scan's findings.</summary>
/// <param name="Total">Findings that match the filters, on every page of the list.</param>
public record ScanFindingListDto(IReadOnlyList<ScanIssueDto> Items, int Total, int Page, int PageSize);

/// <summary>A scan's findings counted by rule.</summary>
/// <param name="Total">Findings that match the filters.</param>
/// <param name="AnyViewportTotal">Findings that match the filters other than the screen size.</param>
/// <param name="Viewports">For each of the scan's screen sizes, the findings at it that match the other filters.</param>
/// <param name="Modes">For a scan with extra modes, the findings in each mode (the default included) that match the other filters.</param>
/// <param name="AnyModeTotal">Findings that match the filters other than the mode.</param>
public record ScanRuleGroupListDto(
    IReadOnlyList<ScanRuleGroupDto> Items,
    int Total,
    int AnyViewportTotal,
    IReadOnlyList<ScanViewportCountDto> Viewports,
    IReadOnlyList<ScanModeCountDto>? Modes = null,
    int AnyModeTotal = 0);

public record ScanViewportCountDto(string Viewport, int Count);

/// <summary>The findings in one mode that match the other filters.</summary>
public record ScanModeCountDto(string Mode, int Count);

/// <summary>The findings of one rule.</summary>
/// <param name="Impact">The severity of the rule's first finding.</param>
/// <param name="Criteria">The WCAG success criteria the rule checks; empty for best practices.</param>
/// <param name="Viewports">The screen sizes the elements failed the rule at.</param>
/// <param name="ElementCount">Findings: one per element and page.</param>
/// <param name="PageCount">Pages with at least one of them.</param>
public record ScanRuleGroupDto(
    string RuleId,
    string Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    int ElementCount,
    int PageCount);

/// <param name="Error">Why the page failed or was skipped, or the viewports it was not checked in, in English; kept for older clients.</param>
/// <param name="Problem">Why the page failed or was skipped, as a code and values to show in any language.</param>
/// <param name="ViewportProblems">For a checked page, the viewports it could not be checked in, and why.</param>
/// <param name="Viewports">The viewports the page was checked in; empty until it is checked.</param>
/// <param name="HasScreenshot">A full-page screenshot is at <c>/api/scans/{scan}/pages/{id}/screenshot</c>.</param>
public record ScanPageDto(
    long Id,
    string Url,
    string? FinalUrl,
    ScanPageStatus Status,
    ScanPageReason? Reason,
    int? HttpStatus,
    string? Title,
    string? Error,
    ScanProblem? Problem,
    IReadOnlyList<ViewportProblem>? ViewportProblems,
    int Depth,
    IReadOnlyList<string> Viewports,
    int IssueCount,
    bool HasScreenshot,
    string? State = null,
    bool HasKeyboard = false,
    IReadOnlyList<string>? SkippedModes = null);

/// <summary>The keyboard walk of one page (<c>docs/keyboard-checks.md</c>).</summary>
/// <param name="Viewport">The screen size the walk was made in: the scan's first.</param>
/// <param name="HasScreenshot">Whether <c>GET …/keyboard/screenshot</c> has the page screenshot the stops are placed on.</param>
public record ScanPageKeyboardDto(
    long PageId, string Url, string? FinalUrl, string? Title, string? Viewport, bool HasScreenshot, KeyboardWalk Walk);

/// <param name="Id">The finding: one element on one page, an occurrence of the issue <paramref name="IssueId"/>.</param>
/// <param name="PageUrl">The address of the page the element is on.</param>
/// <param name="IssueId">The project's issue (the same rule on the same element on any page and in any scan); empty for findings stored before issues were grouped. See <c>GET /api/scans/{id}/issue-groups</c>.</param>
/// <param name="Kind"><c>violation</c> when the element failed the rule, <c>needsReview</c> when the engine could not decide.</param>
/// <param name="BestPractice">The rule checks good practice that no success criterion requires.</param>
/// <param name="Criteria">The WCAG success criteria the rule checks; empty for best practices.</param>
/// <param name="Viewports">The viewports the element failed the rule in.</param>
/// <param name="HasScreenshot">A framed screenshot of the element is at <c>/api/scans/{scan}/issues/{id}/screenshot</c>.</param>
/// <param name="ScreenshotSkip">Why there is no screenshot; null when there is one or for issues stored before screenshots.</param>
/// <param name="HasBeforeScreenshot">
/// For findings of the layout checks: the element before the page was changed is at
/// <c>/api/scans/{scan}/issues/{id}/screenshot/before</c>, and the screenshot above shows it after the change.
/// </param>
public record ScanIssueDto(
    long Id,
    long? PageId,
    string? PageUrl,
    long? IssueId,
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    string? Selector,
    string? Html,
    bool HasScreenshot,
    ScreenshotSkip? ScreenshotSkip,
    bool HasBeforeScreenshot = false,
    IReadOnlyList<string>? Modes = null);
