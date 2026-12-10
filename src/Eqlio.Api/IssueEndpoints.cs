using System.Linq.Expressions;
using Eqlio.Api.Accounts;
using Eqlio.Api.Teams;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Trackers;
using Eqlio.Core.Wcag;
using Eqlio.Core.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>
/// Findings grouped by issue: the same rule failing on the same element (for example in a shared header) is one
/// issue with an occurrence on every page it is on.
/// </summary>
public static partial class IssueEndpoints
{
    /// <summary>How many affected pages an issue lists by name.</summary>
    public const int SamplePageCount = 5;

    /// <summary>How many scans that found an issue its detail lists.</summary>
    public const int ScanHistoryCount = 20;

    public static void MapIssueEndpoints(this RouteGroupBuilder api)
    {
        var issues = api.MapGroup("").WithTags("Issues");
        MapComparisonEndpoints(issues);
        MapCollaborationEndpoints(issues);
        issues.MapGet("/scans/{id:guid}/issue-groups", ScanIssues)
            .WithSummary("The scan's findings grouped by issue, filtered, sorted and in pages")
            .WithQuery(ApiDocumentation.IssueListQuery)
            .Produces<IssueListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapGet("/projects/{id:guid}/issues", ProjectIssues)
            .WithSummary("The project's issues, each counted in the latest scan that found it")
            .WithQuery(ApiDocumentation.IssueListQuery)
            .Produces<IssueListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapGet("/issues/{issueId:long}", Show)
            .WithSummary("One issue with its rule, success criteria, scans and affected pages")
            .Produces<IssueDetailDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapPatch("/issues/{issueId:long}", Update)
            .WithSummary("Change an issue's status, note, review decision or assignee")
            .Produces<IssueStateDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapPost("/issues/status", UpdateMany).ChecksProjectRolesItself()
            .WithSummary("Change the status, note, review decision or assignee of several issues")
            .Produces<IssueBulkResultDto>()
            .ProducesValidationProblem();
        MapFilteredChangeEndpoints(issues);
        issues.MapGet("/scans/{id:guid}/issue-groups/export", ExportScanIssues)
            .WithSummary("The scan's whole filtered issue list as a CSV or JSON download")
            .WithQuery([.. ApiDocumentation.ExportQuery, .. ApiDocumentation.IssueListQuery.Where(p => p.Item1 is not ("page" or "pageSize"))])
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .Produces<IssueExportDto>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapGet("/projects/{id:guid}/issues/export", ExportProjectIssues)
            .WithSummary("The project's whole filtered issue list as a CSV or JSON download")
            .WithQuery([.. ApiDocumentation.ExportQuery, .. ApiDocumentation.IssueListQuery.Where(p => p.Item1 is not ("page" or "pageSize"))])
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .Produces<IssueExportDto>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>How many status changes an issue's detail lists.</summary>
    public const int HistoryCount = 50;

    /// <summary>Changes one issue's status, its note, or both; records who changed it and when.</summary>
    private static async Task<IResult> Update(
        long issueId, IssueStatusRequest request, HttpContext context, UserManager<EqlioUser> users, EqlioDbContext db,
        IIssueNotificationQueue notifications, IIssueTrackerQueue trackers, CancellationToken cancellationToken)
    {
        var errors = request.Validate(requireStatus: false);
        var assignee = await AssigneeAsync(db, request.Assignee, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await db.Issues.AnyAsync(issue => issue.Id == issueId, cancellationToken))
        {
            return Results.NotFound();
        }

        if (!await AssigneeMayWorkOnAsync(db, assignee, [issueId], cancellationToken))
        {
            return AssigneeMayNotWorkOn();
        }

        if (request.Review is not null &&
            !await db.Issues.AnyAsync(issue => issue.Id == issueId && issue.Kind == ScanIssueKind.NeedsReview, cancellationToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["review"] = ["Only results the rule engine could not decide on take a review decision."],
            });
        }

        await SetAndNotifyAsync(db, [issueId], request.ToChange(assignee), UserId(context, users), notifications, trackers, cancellationToken);
        return Results.Ok(await StateAsync(db, issueId, cancellationToken));
    }

    /// <summary>Sets the status (and optionally the note) of several issues at once.</summary>
    private static async Task<IResult> UpdateMany(
        IssueStatusRequest request, HttpContext context, UserManager<EqlioUser> users, EqlioDbContext db,
        IIssueNotificationQueue notifications, IIssueTrackerQueue trackers, CancellationToken cancellationToken)
    {
        var errors = request.Validate(requireStatus: true);
        var assignee = await AssigneeAsync(db, request.Assignee, errors, cancellationToken);
        var ids = request.Ids?.Distinct().ToArray() ?? [];
        if (ids.Length == 0 || ids.Length > IssueStatusRules.MaxBulkCount)
        {
            errors["ids"] = [$"Choose from 1 to {IssueStatusRules.MaxBulkCount} issues."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // Issues of projects the user cannot see are unknown to them; in each project they see, their role there decides.
        var access = await context.ProjectAccessAsync();
        var known = (await (from issue in db.Issues
                            join project in db.Projects on issue.ProjectId equals project.Id
                            where ids.Contains(issue.Id)
                            select new { issue.Id, issue.Kind, project.TeamId })
                .ToListAsync(cancellationToken))
            .Where(issue => access.CanSee(issue.TeamId))
            .ToList();
        if (known.Count == ids.Length && known.Any(issue => access.RoleIn(issue.TeamId) < UserRole.Member))
        {
            return RoleMiddleware.Forbidden();
        }

        if (known.Count != ids.Length)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["ids"] = [$"Unknown issues: {string.Join(", ", ids.Except(known.Select(issue => issue.Id)))}."],
            });
        }

        if (!await AssigneeMayWorkOnAsync(db, assignee, ids, cancellationToken))
        {
            return AssigneeMayNotWorkOn();
        }

        if (request.Review is not null && known.Any(issue => issue.Kind != ScanIssueKind.NeedsReview))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["review"] = ["Only results the rule engine could not decide on take a review decision."],
            });
        }

        var changed = await SetAndNotifyAsync(db, ids, request.ToChange(assignee), UserId(context, users), notifications, trackers, cancellationToken);
        return Results.Ok(new IssueBulkResultDto(changed.Count));
    }

    private static Guid? UserId(HttpContext context, UserManager<EqlioUser> users) =>
        Guid.TryParse(users.GetUserId(context.User), out var id) ? id : null;

    /// <summary>An issue's status, note and its most recent changes.</summary>
    private static async Task<IssueStateDto> StateAsync(EqlioDbContext db, long issueId, CancellationToken cancellationToken)
    {
        var issue = await db.Issues
            .AsNoTracking()
            .Where(i => i.Id == issueId)
            .Select(i => new
            {
                i.Status,
                i.Note,
                i.StatusChangedAt,
                i.ReopenedAt,
                i.Review,
                Assignee = db.Users.Where(u => u.Id == i.AssigneeId).Select(u => new IssueUserDto(u.Id, u.Email!)).FirstOrDefault(),
            })
            .FirstAsync(cancellationToken);
        var history = await db.IssueStatusChanges
            .AsNoTracking()
            .Where(c => c.IssueId == issueId)
            .OrderByDescending(c => c.ChangedAt)
            .ThenByDescending(c => c.Id)
            .Take(HistoryCount)
            .Select(c => new IssueStatusChangeDto(
                c.FromStatus,
                c.ToStatus,
                c.NoteChanged,
                c.Note,
                c.ReviewChanged,
                c.Review,
                c.Cause,
                db.Users.Where(u => u.Id == c.UserId).Select(u => u.Email).FirstOrDefault(),
                c.ScanId,
                c.ChangedAt,
                c.AssignmentChanged,
                db.Users.Where(u => u.Id == c.FromAssigneeId).Select(u => u.Email).FirstOrDefault(),
                db.Users.Where(u => u.Id == c.ToAssigneeId).Select(u => u.Email).FirstOrDefault()))
            .ToListAsync(cancellationToken);
        return new IssueStateDto(issue.Status, issue.Note, issue.StatusChangedAt, issue.ReopenedAt, issue.Review, history, issue.Assignee);
    }

    /// <summary>The issues a scan found, filtered, sorted and one page of them.</summary>
    private static async Task<IResult> ScanIssues(Guid id, HttpRequest request, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var query = IssueQuery.Parse(request.Query, out var errors, request.HttpContext.User.UserId());
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await db.Scans.AnyAsync(scan => scan.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var scope = db.ScanIssues.Where(o => o.ScanId == id && o.IssueId != null);
        return Results.Ok(await ListAsync(db, scope, query, cancellationToken));
    }

    /// <summary>
    /// Every issue of a project, counted in the latest scan that found it; filtered, sorted and one page of them.
    /// </summary>
    private static async Task<IResult> ProjectIssues(Guid id, HttpRequest request, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var query = IssueQuery.Parse(request.Query, out var errors, request.HttpContext.User.UserId());
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await db.Projects.AnyAsync(project => project.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var scope = db.ScanIssues.Where(o =>
            o.Issue != null && o.Issue.ProjectId == id && o.ScanId == o.Issue.LastScanId);
        return Results.Ok(await ListAsync(db, scope, query, cancellationToken, manualProject: id));
    }

    /// <param name="manualProject">The project whose manual issues the list includes; empty for a scan's list.</param>
    internal static async Task<IssueListDto> ListAsync(
        EqlioDbContext db, IQueryable<ScanIssue> scope, IssueQuery query, CancellationToken cancellationToken, Guid? manualProject = null)
    {
        var filtered = query.FilterOccurrences(db, scope);
        var rows = WithManual(db, Rows(db, filtered, query), manualProject, query);

        var total = await rows.CountAsync(cancellationToken);
        List<long> ids;
        Dictionary<long, IssuePriorityResult> priorities;
        if (query.Sort == IssueSort.Priority)
        {
            // The priority is computed, not stored, so the whole list is read and sorted here.
            var all = await rows.ToListAsync(cancellationToken);
            priorities = await PrioritiesAsync(db, filtered, all, cancellationToken);
            ids = [.. ByPriority(all, priorities, query.Descending).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)];
        }
        else
        {
            ids = await Sort(rows, query)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(row => row.IssueId)
                .ToListAsync(cancellationToken);
            var shown = ids.Count == 0 ? [] : await rows.Where(row => ids.Contains(row.IssueId)).ToListAsync(cancellationToken);
            priorities = await PrioritiesAsync(db, filtered, shown, cancellationToken);
        }

        var occurrences = ids.Count == 0
            ? []
            : await Occurrences(db, filtered.Where(o => ids.Contains(o.IssueId!.Value))).ToListAsync(cancellationToken);
        var groups = Group(occurrences, query.Language).ToDictionary(group => group.Id);
        if (manualProject is not null && ids.Any(id => !groups.ContainsKey(id)))
        {
            var manualIds = ids.Where(id => !groups.ContainsKey(id)).ToArray();
            foreach (var manual in await ManualGroupsAsync(db, manualIds, query.Language, cancellationToken))
            {
                groups[manual.Id] = manual;
            }
        }

        var criteria = await CriteriaAsync(scope, query.Language, cancellationToken);
        if (manualProject is { } project)
        {
            var manualCriteria = await db.Issues
                .Where(i => i.ProjectId == project && i.Source == IssueSource.Manual && i.Criterion != null)
                .Select(i => i.Criterion!)
                .Distinct()
                .ToListAsync(cancellationToken);
            var numbers = criteria.Select(c => c.Number).Union(manualCriteria, StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
            criteria = CriterionDto.For(
                [
                    .. WcagCatalog.All.Where(c => numbers.Contains(c.Number)).Select(c => c.Number),
                    .. Core.Audits.Europe.En301549.ManualClauses.Where(numbers.Contains),
                    .. Core.Audits.Europe.BitvSteps.OwnNumbers.Where(n => Core.Audits.Europe.BitvSteps.IsLawCheck(n) && numbers.Contains(n)),
                ],
                query.Language);
        }

        var assignees = ids.Count == 0
            ? []
            : await db.Issues
                .Where(i => ids.Contains(i.Id) && i.AssigneeId != null)
                .Join(db.Users, i => i.AssigneeId, u => u.Id, (i, u) => new { i.Id, User = new IssueUserDto(u.Id, u.Email!) })
                .ToDictionaryAsync(row => row.Id, row => row.User, cancellationToken);

        return new IssueListDto(
            [
                .. ids.Select(id => groups[id] with
                {
                    Assignee = assignees.GetValueOrDefault(id),
                    Priority = priorities.TryGetValue(id, out var priority) ? IssuePriorityDto.From(priority) : null,
                }),
            ],
            total,
            query.Page,
            query.PageSize,
            criteria);
    }

    /// <summary>
    /// Adds the project's manual issues (recorded from audits) that match the filters to <paramref name="rows"/>. They
    /// have no occurrences: filters on screen sizes and on changes between scans match none of them, and asking only
    /// for issues on several pages leaves them out.
    /// </summary>
    private static IQueryable<IssueRow> WithManual(EqlioDbContext db, IQueryable<IssueRow> rows, Guid? project, IssueQuery query)
    {
        if (project is not { } projectId ||
            !query.Kinds.Contains(ScanIssueKind.Violation) ||
            query.Viewports.Count > 0 ||
            query.Modes is { Count: > 0 } ||
            query.Changes.Count > 0 ||
            query.Shared == true)
        {
            return rows;
        }

        var issues = db.Issues.Where(i => i.ProjectId == projectId && i.Source == IssueSource.Manual);
        if (query.Url is not null)
        {
            var url = query.Url.ToLowerInvariant();
            issues = issues.Where(i => i.PageUrl != null && i.PageUrl.ToLower().Contains(url));
        }

        if (query.Element is not null)
        {
            var element = query.Element.ToLowerInvariant();
            issues = issues.Where(i => i.Selector != null && i.Selector.ToLower().Contains(element));
        }

        if (query.CriterionNumbers() is { } numbers)
        {
            // Issues recorded from an EN 301 549 clause checked by hand carry the clause as their criterion.
            var criteria = numbers.Concat(query.ManualClauseNumbers()).ToArray();
            issues = issues.Where(i => i.Criterion != null && criteria.Contains(i.Criterion));
        }

        if (query.Rgaa is { Count: > 0 })
        {
            // Issues recorded from an RGAA criterion carry its key (RGAA-1.1).
            var keys = query.RgaaKeys().ToArray();
            issues = issues.Where(i => i.Criterion != null && keys.Contains(i.Criterion));
        }

        var manual = issues.Select(i => new IssueRow
        {
            IssueId = i.Id,
            Manual = true,
            OccurrenceCount = 1,
            PageCount = i.PageUrl == null ? 0 : 1,
            ImpactRank = i.Impact == "critical" ? 0 : i.Impact == "serious" ? 1 : i.Impact == "moderate" ? 2 : i.Impact == "minor" ? 3 : 4,
            RuleId = i.RuleId,
            FirstSeenAt = i.FirstSeenAt,
            LastSeenAt = i.LastSeenAt,
            Status = i.Status,
            Review = i.Review,
            AssigneeId = i.AssigneeId,
        });
        return rows.Concat(Filter(manual, query));
    }

    /// <summary>Manual issues as list items.</summary>
    private static async Task<List<IssueGroupDto>> ManualGroupsAsync(
        EqlioDbContext db, long[] ids, string language, CancellationToken cancellationToken)
    {
        var issues = await db.Issues.AsNoTracking()
            .Where(i => ids.Contains(i.Id) && i.Source == IssueSource.Manual)
            .ToListAsync(cancellationToken);
        return
        [
            .. issues.Select(i => new IssueGroupDto(
                i.Id,
                null,
                ScanIssueKind.Violation,
                i.RuleId,
                i.Impact ?? "serious",
                i.Title ?? string.Empty,
                null,
                false,
                CriterionDto.For(i.Criterion is null ? [] : [i.Criterion], language),
                [],
                1,
                i.PageUrl is null ? 0 : 1,
                [],
                i.FirstSeenAt,
                i.LastSeenAt,
                i.Status,
                i.ReopenedAt,
                i.Review,
                IssueSource.Manual,
                i.Title,
                i.PageUrl,
                i.Selector,
                i.AuditId,
                TestSessionId: i.TestSessionId,
                Rgaa: RgaaNumbers(null, i.Criterion),
                AiReview: AiReviewName(i.AiReview))),
        ];
    }

    /// <summary>
    /// The issues of the filtered occurrences with their counts, filtered by the issue's own fields. Counted and sorted
    /// in the database, so only the issues shown are read in full.
    /// </summary>
    private static IQueryable<IssueRow> Rows(EqlioDbContext db, IQueryable<ScanIssue> filtered, IssueQuery query)
    {
        var rows =
            from g in filtered
                .GroupBy(o => o.IssueId!.Value)
                .Select(g => new
                {
                    IssueId = g.Key,
                    OccurrenceCount = g.Count(),
                    PageCount = g.Select(o => o.PageId).Distinct().Count(),
                    ImpactRank = g.Min(o =>
                        o.Impact == "critical" ? 0 : o.Impact == "serious" ? 1 : o.Impact == "moderate" ? 2 : o.Impact == "minor" ? 3 : 4),
                })
            join issue in db.Issues on g.IssueId equals issue.Id
            select new IssueRow
            {
                IssueId = g.IssueId,
                Manual = false,
                OccurrenceCount = g.OccurrenceCount,
                PageCount = g.PageCount,
                ImpactRank = g.ImpactRank,
                RuleId = issue.RuleId,
                FirstSeenAt = issue.FirstSeenAt,
                LastSeenAt = issue.LastSeenAt,
                Status = issue.Status,
                Review = issue.Review,
                AssigneeId = issue.AssigneeId,
            };

        return Filter(rows, query);
    }

    /// <summary>Keeps the issues the filters on the whole issue ask for: its status, review decision, severity and assignee.</summary>
    private static IQueryable<IssueRow> Filter(IQueryable<IssueRow> rows, IssueQuery query)
    {
        if (query.Statuses.Count > 0)
        {
            var statuses = query.Statuses.ToArray();
            rows = rows.Where(row => statuses.Contains(row.Status));
        }

        if (query.Reviews.Count > 0)
        {
            var pending = query.Reviews.Contains(null);
            var reviews = query.Reviews.OfType<IssueReview>().ToArray();
            rows = rows.Where(row => (pending && row.Review == null) || (row.Review != null && reviews.Contains(row.Review.Value)));
        }

        if (query.Impacts.Count > 0)
        {
            var ranks = query.Impacts.Select(ImpactRank).ToArray();
            rows = rows.Where(row => ranks.Contains(row.ImpactRank));
        }

        if (query.Unassigned)
        {
            rows = rows.Where(row => row.AssigneeId == null);
        }
        else if (query.AssigneeId is { } assignee)
        {
            rows = rows.Where(row => row.AssigneeId == assignee);
        }

        return rows;
    }

    /// <summary>Orders by the chosen column, then by severity, pages, rule and id, so pages never overlap.</summary>
    private static IQueryable<IssueRow> Sort(IQueryable<IssueRow> rows, IssueQuery query)
    {
        IOrderedQueryable<IssueRow> ordered = query.Sort switch
        {
            // A lower rank is more severe, so the most severe come first when descending.
            IssueSort.Impact => query.Descending ? rows.OrderBy(r => r.ImpactRank) : rows.OrderByDescending(r => r.ImpactRank),
            IssueSort.Occurrences => By(rows, r => r.OccurrenceCount, query.Descending),
            IssueSort.Rule => By(rows, r => r.RuleId, query.Descending),
            IssueSort.FirstSeen => By(rows, r => r.FirstSeenAt, query.Descending),
            IssueSort.LastSeen => By(rows, r => r.LastSeenAt, query.Descending),
            // The priority is computed after reading (see ByPriority); in the database the list falls back to pages.
            _ => By(rows, r => r.PageCount, query.Descending),
        };

        return ordered
            .ThenBy(r => r.ImpactRank)
            .ThenByDescending(r => r.PageCount)
            .ThenBy(r => r.RuleId)
            .ThenBy(r => r.IssueId);
    }

    /// <summary>
    /// Orders by priority, then as <see cref="Sort"/> does: by severity, pages, rule and id, so the order is always
    /// the same for the same issues.
    /// </summary>
    private static IEnumerable<long> ByPriority(
        IEnumerable<IssueRow> rows, IReadOnlyDictionary<long, IssuePriorityResult> priorities, bool descending)
    {
        double Score(IssueRow row) => priorities.TryGetValue(row.IssueId, out var p) ? p.Score : 0;
        var ordered = descending ? rows.OrderByDescending(Score) : rows.OrderBy(Score);
        return ordered
            .ThenBy(r => r.ImpactRank)
            .ThenByDescending(r => r.PageCount)
            .ThenBy(r => r.RuleId, StringComparer.Ordinal)
            .ThenBy(r => r.IssueId)
            .Select(r => r.IssueId);
    }

    /// <summary>
    /// The priority of each of <paramref name="rows"/> (see <see cref="IssuePriority"/>), counted in the list's
    /// filtered occurrences: the pages it is on there, the pages its scan checked, its rule's criteria and whether it is
    /// on one of the project's important pages.
    /// </summary>
    private static async Task<Dictionary<long, IssuePriorityResult>> PrioritiesAsync(
        EqlioDbContext db, IQueryable<ScanIssue> filtered, IReadOnlyCollection<IssueRow> rows, CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, IssuePriorityResult>();
        if (rows.Count == 0)
        {
            return result;
        }

        // Every issue of a list belongs to the same project.
        var firstId = rows.First().IssueId;
        var projectId = await db.Issues.Where(i => i.Id == firstId).Select(i => i.ProjectId).FirstAsync(cancellationToken);
        var important = await ImportantPagesAsync(db, projectId, cancellationToken);

        var scanIds = rows.Where(r => !r.Manual).Select(r => r.IssueId).ToArray();
        var inRows = filtered.Where(o => scanIds.Contains(o.IssueId!.Value));
        var firstOccurrences = inRows.GroupBy(o => o.IssueId).Select(g => g.Min(o => o.Id));
        var firsts = scanIds.Length == 0
            ? []
            : await db.ScanIssues.AsNoTracking()
                .Where(o => firstOccurrences.Contains(o.Id))
                .Select(o => new
                {
                    IssueId = o.IssueId!.Value,
                    o.ScanId,
                    Criteria = o.EngineRule == null ? null : o.EngineRule.Criteria,
                    o.Tags,
                })
                .ToListAsync(cancellationToken);

        var scans = firsts.Select(f => f.ScanId).Distinct().ToArray();
        var checkedPages = await db.ScanPages
            .Where(p => scans.Contains(p.ScanId) && p.Status == ScanPageStatus.Completed)
            .GroupBy(p => p.ScanId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);

        var importantIssues = new HashSet<long>();
        if (important.Any && scanIds.Length > 0)
        {
            var pages = await db.ScanPages.AsNoTracking()
                .Where(p => inRows.Any(o => o.PageId == p.Id))
                .Select(p => new { p.Id, p.Url, p.FinalUrl })
                .ToListAsync(cancellationToken);
            var importantPages = pages.Where(p => important.IsMatch(p.Url) || important.IsMatch(p.FinalUrl)).Select(p => p.Id).ToArray();
            if (importantPages.Length > 0)
            {
                importantIssues = [.. await inRows
                    .Where(o => o.PageId != null && importantPages.Contains(o.PageId.Value))
                    .Select(o => o.IssueId!.Value)
                    .Distinct()
                    .ToListAsync(cancellationToken)];
            }
        }

        var manualIds = rows.Where(r => r.Manual).Select(r => r.IssueId).ToArray();
        var manual = manualIds.Length == 0
            ? []
            : await db.Issues.AsNoTracking()
                .Where(i => manualIds.Contains(i.Id))
                .Select(i => new { i.Id, i.Criterion, i.PageUrl })
                .ToDictionaryAsync(i => i.Id, cancellationToken);

        var byIssue = firsts.ToDictionary(f => f.IssueId);
        foreach (var row in rows)
        {
            var impact = ImpactOrderName(row.ImpactRank);
            if (row.Manual)
            {
                // A manual issue names at most one page and has no scan to count checked pages in.
                var recorded = manual.GetValueOrDefault(row.IssueId);
                result[row.IssueId] = IssuePriority.Compute(new IssuePriorityInput(
                    impact,
                    row.PageCount,
                    0,
                    recorded?.Criterion is { } criterion ? [criterion] : [],
                    important.IsMatch(recorded?.PageUrl)));
                continue;
            }

            if (!byIssue.TryGetValue(row.IssueId, out var first))
            {
                continue;
            }

            string[] numbers = first.Criteria ?? [.. first.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
            result[row.IssueId] = IssuePriority.Compute(new IssuePriorityInput(
                impact,
                row.PageCount,
                checkedPages.GetValueOrDefault(first.ScanId),
                numbers,
                importantIssues.Contains(row.IssueId)));
        }

        return result;
    }

    private static string ImpactOrderName(int rank) => rank < IssueQuery.ImpactOrder.Count ? IssueQuery.ImpactOrder[rank] : "minor";

    private static IOrderedQueryable<IssueRow> By<TKey>(IQueryable<IssueRow> rows, Expression<Func<IssueRow, TKey>> key, bool descending) =>
        descending ? rows.OrderByDescending(key) : rows.OrderBy(key);

    /// <summary>The success criteria the issues in scope check, for the criterion filter.</summary>
    private static async Task<IReadOnlyList<CriterionDto>> CriteriaAsync(
        IQueryable<ScanIssue> scope, string language, CancellationToken cancellationToken)
    {
        var fromRules = await scope
            .Where(o => o.EngineRule != null)
            .Select(o => o.EngineRule!.Criteria)
            .Distinct()
            .ToListAsync(cancellationToken);
        var fromTags = await scope
            .Where(o => o.EngineRuleId == null)
            .Select(o => o.Tags)
            .Distinct()
            .ToListAsync(cancellationToken);

        var numbers = fromRules.SelectMany(numbers => numbers)
            .Concat(fromTags.SelectMany(tags => tags).Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number))
            .ToHashSet(StringComparer.Ordinal);
        return CriterionDto.For(WcagCatalog.All.Where(c => numbers.Contains(c.Number)).Select(c => c.Number), language);
    }

    /// <summary>
    /// One issue with the rule, the success criteria and, page by page, the elements a scan found it on: by default
    /// the latest scan that found it, or <c>?scan=</c>.
    /// </summary>
    internal static async Task<IResult> Show(
        long issueId, Guid? scan, string? lang, int? page, int? pageSize, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var pageNumber = page ?? 1;
        var size = pageSize ?? IssueQuery.DefaultPageSize;
        if (pageNumber < 1 || size is < 1 or > IssueQuery.MaxPageSize)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [pageNumber < 1 ? "page" : "pageSize"] = [pageNumber < 1
                    ? "Enter a whole number from 1."
                    : $"Enter a whole number from 1 to {IssueQuery.MaxPageSize}."],
            });
        }

        var issue = await db.Issues
            .AsNoTracking()
            .Where(i => i.Id == issueId)
            .Select(i => new
            {
                i.Id,
                i.ProjectId,
                ProjectName = db.Projects.Where(p => p.Id == i.ProjectId).Select(p => p.Name).First(),
                i.Kind,
                i.Review,
                i.RuleId,
                i.FirstSeenAt,
                i.LastSeenAt,
                i.LastScanId,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (issue is null)
        {
            return Results.NotFound();
        }

        if (issue.RuleId == Issue.ManualRuleId && await ManualDetailAsync(db, issueId, lang, cancellationToken) is { } manual)
        {
            return Results.Ok(manual);
        }

        var scans = await db.Scans
            .Where(s => db.ScanIssues.Any(o => o.IssueId == issueId && o.ScanId == s.Id))
            .OrderByDescending(s => s.CreatedAt)
            .Take(ScanHistoryCount)
            .Select(s => new IssueScanDto(s.Id, s.CreatedAt))
            .ToListAsync(cancellationToken);

        var scanId = scan ?? issue.LastScanId ?? scans.FirstOrDefault()?.Id;
        var inScan = db.ScanIssues.AsNoTracking().Where(o => o.IssueId == issueId && o.ScanId == scanId);

        // The counts cover every page; only the elements of one page of pages are read in full.
        var light = await inScan.Select(o => new { o.PageId, o.Impact, o.Viewports, o.Modes }).ToListAsync(cancellationToken);
        if (light.Count == 0)
        {
            return Results.NotFound();
        }

        var rule = await inScan
            .OrderBy(o => o.Id)
            .Select(o => new
            {
                o.Help,
                o.Description,
                o.HelpUrl,
                o.Tags,
                Criteria = o.EngineRule == null ? null : o.EngineRule.Criteria,
                BestPractice = o.EngineRule == null ? (bool?)null : o.EngineRule.BestPractice,
                RuleTags = o.EngineRule == null ? o.Tags : o.EngineRule.Tags,
            })
            .FirstAsync(cancellationToken);
        var createdAt = await db.Scans.Where(s => s.Id == scanId).Select(s => s.CreatedAt).FirstAsync(cancellationToken);

        var pageIds = inScan.Where(o => o.PageId != null).Select(o => o.PageId!.Value).Distinct();
        var pages = await db.ScanPages
            .AsNoTracking()
            .Where(p => pageIds.Contains(p.Id))
            .OrderBy(p => p.Url)
            .ThenBy(p => p.Id)
            .Skip((pageNumber - 1) * size)
            .Take(size)
            .Select(p => new { p.Id, p.Url, p.Title })
            .ToListAsync(cancellationToken);
        var shownPageIds = pages.Select(p => p.Id).ToList();
        var elements = await inScan
            .Where(o => o.PageId != null && shownPageIds.Contains(o.PageId.Value))
            .OrderBy(o => o.Id)
            .Select(o => new
            {
                o.Id,
                PageId = o.PageId!.Value,
                o.Impact,
                o.Viewports,
                o.Modes,
                o.Selector,
                o.Html,
                HasScreenshot = o.ScreenshotPath != null,
                o.ScreenshotSkip,
                HasBeforeScreenshot = o.BeforeScreenshotPath != null,
            })
            .ToListAsync(cancellationToken);

        var language = CriterionDto.Language(lang);
        var state = await StateAsync(db, issueId, cancellationToken);
        var numbers = rule.Criteria ?? [.. rule.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
        var pageCount = light.Where(o => o.PageId is not null).Select(o => o.PageId).Distinct().Count();
        var important = await ImportantPagesAsync(db, issue.ProjectId, cancellationToken);
        var checkedPages = await db.ScanPages.CountAsync(p => p.ScanId == scanId && p.Status == ScanPageStatus.Completed, cancellationToken);
        var onImportantPage = important.Any && (await db.ScanPages.AsNoTracking()
                .Where(p => pageIds.Contains(p.Id))
                .Select(p => new { p.Url, p.FinalUrl })
                .ToListAsync(cancellationToken))
            .Any(p => important.IsMatch(p.Url) || important.IsMatch(p.FinalUrl));
        var priority = IssuePriority.Compute(new IssuePriorityInput(
            light.Select(o => o.Impact).MinBy(ImpactRank), pageCount, checkedPages, numbers, onImportantPage));

        return Results.Ok(new IssueDetailDto(
            issue.Id,
            issue.ProjectId,
            issue.ProjectName,
            scanId!.Value,
            createdAt,
            // A result a person decided is a problem counts as a failure.
            issue.Review == IssueReview.Problem ? ScanIssueKind.Violation : issue.Kind,
            issue.RuleId,
            light.Select(o => o.Impact).MinBy(ImpactRank)!,
            rule.Help,
            rule.Description,
            rule.HelpUrl,
            rule.BestPractice ?? rule.Tags.Contains("best-practice"),
            CriterionDto.For(numbers, language),
            [.. light.SelectMany(o => o.Viewports).Distinct().Order(StringComparer.Ordinal)],
            light.Count,
            pageCount,
            issue.FirstSeenAt,
            issue.LastSeenAt,
            state,
            scans,
            new IssuePagesDto(
                [
                    .. pages.Select(p => new IssueDetailPageDto(
                        p.Id,
                        p.Url,
                        p.Title,
                        [
                            .. elements.Where(e => e.PageId == p.Id).Select(e => new IssueElementDto(
                                e.Id, e.Impact, e.Viewports, e.Selector, e.Html, e.HasScreenshot, e.ScreenshotSkip, e.HasBeforeScreenshot,
                                ProjectRules.OrderModes(e.Modes))),
                        ])),
                ],
                pageCount,
                pageNumber,
                size),
            Priority: IssuePriorityDto.From(priority),
            Modes: ProjectRules.OrderModes(light.SelectMany(o => o.Modes)),
            Rgaa: RgaaNumbers(rule.RuleTags, null)));
    }

    /// <summary>The project's important page patterns.</summary>
    private static async Task<ImportantPages> ImportantPagesAsync(EqlioDbContext db, Guid projectId, CancellationToken cancellationToken)
    {
        var settings = await db.Projects.AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => p.Settings)
            .FirstOrDefaultAsync(cancellationToken);
        return new ImportantPages(settings?.ImportantPatterns ?? []);
    }

    /// <summary>A manual issue: what was recorded, with the audit it came from; it has no scans or elements.</summary>
    private static async Task<IssueDetailDto?> ManualDetailAsync(EqlioDbContext db, long issueId, string? lang, CancellationToken cancellationToken)
    {
        var issue = await db.Issues.AsNoTracking()
            .Where(i => i.Id == issueId && i.Source == IssueSource.Manual)
            .Select(i => new
            {
                Issue = i,
                ProjectName = db.Projects.Where(p => p.Id == i.ProjectId).Select(p => p.Name).First(),
                AuditName = db.Audits.Where(a => a.Id == i.AuditId).Select(a => a.Name).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (issue is null)
        {
            return null;
        }

        var i = issue.Issue;
        return new IssueDetailDto(
            i.Id,
            i.ProjectId,
            issue.ProjectName,
            null,
            null,
            ScanIssueKind.Violation,
            i.RuleId,
            i.Impact ?? "serious",
            i.Title ?? string.Empty,
            null,
            null,
            false,
            CriterionDto.For(i.Criterion is null ? [] : [i.Criterion], CriterionDto.Language(lang)),
            [],
            1,
            i.PageUrl is null ? 0 : 1,
            i.FirstSeenAt,
            i.LastSeenAt,
            await StateAsync(db, issueId, cancellationToken),
            [],
            new IssuePagesDto([], 0, 1, IssueQuery.DefaultPageSize),
            IssueSource.Manual,
            i.Title,
            i.PageUrl,
            i.Selector,
            i.AuditId,
            issue.AuditName,
            IssuePriorityDto.From(IssuePriority.Compute(new IssuePriorityInput(
                i.Impact ?? "serious",
                i.PageUrl is null ? 0 : 1,
                0,
                i.Criterion is null ? [] : [i.Criterion],
                (await ImportantPagesAsync(db, i.ProjectId, cancellationToken)).IsMatch(i.PageUrl)))),
            TestSessionId: i.TestSessionId,
            Rgaa: RgaaNumbers(null, i.Criterion),
            AiReview: AiReviewName(i.AiReview));
    }

    private static string? AiReviewName(Eqlio.Core.Ai.Review.AiReviewKind? kind) =>
        kind is { } k ? Eqlio.Core.Ai.Review.AiReviewer.Name(k) : null;

    private static IQueryable<OccurrenceRow> Occurrences(EqlioDbContext db, IQueryable<ScanIssue> query) =>
        from o in query
        join p in db.ScanPages on o.PageId equals p.Id into pages
        from page in pages.DefaultIfEmpty()
        select new OccurrenceRow(
            o.IssueId!.Value,
            o.ScanId,
            o.Kind,
            o.RuleId,
            o.Impact,
            o.Help,
            o.HelpUrl,
            // Newer findings keep their tags on the rule catalog entry; the RGAA tests are read from them.
            o.EngineRule == null ? o.Tags : o.EngineRule.Tags,
            o.EngineRule == null ? null : o.EngineRule.Criteria,
            o.EngineRule == null ? null : o.EngineRule.BestPractice,
            o.Viewports,
            o.Modes,
            o.PageId,
            page == null ? null : page.Url,
            o.Issue!.FirstSeenAt,
            o.Issue.LastSeenAt,
            o.Issue.Status,
            o.Issue.ReopenedAt,
            o.Issue.Review);

    private static IEnumerable<IssueGroupDto> Group(List<OccurrenceRow> occurrences, string language) =>
        occurrences
            .GroupBy(o => o.IssueId)
            .Select(group =>
            {
                var first = group.First();
                var pages = group
                    .Where(o => o.PageId is not null)
                    .GroupBy(o => o.PageId!.Value)
                    .Select(page => new IssuePageDto(page.Key, page.First().PageUrl ?? string.Empty))
                    .OrderBy(page => page.Url, StringComparer.Ordinal)
                    .ToList();
                var numbers = first.Criteria ?? [.. first.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
                return new IssueGroupDto(
                    group.Key,
                    first.ScanId,
                    first.Kind,
                    first.RuleId,
                    group.Select(o => o.Impact).MinBy(ImpactRank)!,
                    first.Help,
                    first.HelpUrl,
                    first.BestPractice ?? first.Tags.Contains("best-practice"),
                    CriterionDto.For(numbers, language),
                    [.. group.SelectMany(o => o.Viewports).Distinct().Order(StringComparer.Ordinal)],
                    group.Count(),
                    pages.Count,
                    [.. pages.Take(SamplePageCount)],
                    first.FirstSeenAt,
                    first.LastSeenAt,
                    first.Status,
                    first.ReopenedAt,
                    first.Review,
                    Modes: ProjectRules.OrderModes(group.SelectMany(o => o.Modes)),
                    Rgaa: RgaaNumbers(first.Tags, null));
            });

    /// <summary>
    /// The RGAA criteria an issue belongs to (<c>1.1</c>): from the tests its rule names, or for an issue recorded
    /// from an audit under the RGAA, the criterion it was recorded from.
    /// </summary>
    internal static IReadOnlyList<string> RgaaNumbers(IEnumerable<string>? tags, string? criterion) =>
    [
        .. (criterion is not null && Core.Audits.France.Rgaa.Find(criterion) is { } recorded
                ? [recorded]
                : Core.Audits.France.Rgaa.FromEngineTags(tags ?? []))
            .Select(c => c.Number),
    ];

    private static int ImpactRank(string impact) => impact switch
    {
        "critical" => 0,
        "serious" => 1,
        "moderate" => 2,
        "minor" => 3,
        _ => 4,
    };

    /// <summary>An issue's counts in the list's scope, as the database sorts them.</summary>
    private sealed class IssueRow
    {
        public long IssueId { get; init; }

        /// <summary>An issue recorded from an audit, without occurrences.</summary>
        public bool Manual { get; init; }

        public int OccurrenceCount { get; init; }

        public int PageCount { get; init; }

        public int ImpactRank { get; init; }

        public string RuleId { get; init; } = string.Empty;

        public DateTimeOffset FirstSeenAt { get; init; }

        public DateTimeOffset LastSeenAt { get; init; }

        public IssueStatus Status { get; init; }

        public IssueReview? Review { get; init; }

        public Guid? AssigneeId { get; init; }
    }

    private sealed record OccurrenceRow(
        long IssueId,
        Guid ScanId,
        ScanIssueKind Kind,
        string RuleId,
        string Impact,
        string Help,
        string? HelpUrl,
        string[] Tags,
        string[]? Criteria,
        bool? BestPractice,
        string[] Viewports,
        string[] Modes,
        long? PageId,
        string? PageUrl,
        DateTimeOffset FirstSeenAt,
        DateTimeOffset LastSeenAt,
        IssueStatus Status,
        DateTimeOffset? ReopenedAt,
        IssueReview? Review);
}

/// <summary>One page of an issue list.</summary>
/// <param name="Total">Issues that match the filters, on every page of the list.</param>
/// <param name="Criteria">The success criteria the issues in the list's scope check, whatever the filters; for choosing a criterion filter.</param>
public record IssueListDto(
    IReadOnlyList<IssueGroupDto> Items,
    int Total,
    int Page,
    int PageSize,
    IReadOnlyList<CriterionDto> Criteria);

/// <summary>One issue with the pages it was found on.</summary>
/// <param name="Id">The project's issue; the findings of <c>GET /api/scans/{id}</c> carry it as <c>issueId</c>.</param>
/// <param name="ScanId">The scan the counts and pages come from.</param>
/// <param name="Impact">The most severe impact among its occurrences.</param>
/// <param name="Viewports">The viewports it was found in on any page.</param>
/// <param name="Modes">The modes it was found in on any page: <c>default</c>, <c>dark</c>, <c>reduced-motion</c>, <c>forced-colors</c>.</param>
/// <param name="Rgaa">
/// The RGAA criteria it belongs to, such as <c>1.1</c>: from the RGAA tests its rule names, or the criterion it was
/// recorded from in an audit under the RGAA (<c>docs/rgaa.md</c>).
/// </param>
/// <param name="OccurrenceCount">Elements found, one per page and element (several on a page that repeats it).</param>
/// <param name="PageCount">Pages it was found on.</param>
/// <param name="SamplePages">Up to five of those pages, by address.</param>
/// <param name="FirstSeenAt">When any scan of the project found it first.</param>
/// <param name="LastSeenAt">When a scan of the project found it last.</param>
/// <param name="Status">Where the issue stands now, whatever scan the list comes from.</param>
/// <param name="ReopenedAt">When a scan found it again after it had been fixed; empty otherwise.</param>
/// <param name="Review">A person's decision on a result the engine could not decide on; empty while there is none.</param>
/// <param name="Source">scan, or manual for an issue recorded from a failed criterion of an audit; a manual issue has no scan.</param>
/// <param name="Title">A manual issue's description; it is also its <c>help</c>.</param>
/// <param name="PageUrl">The page a manual issue names.</param>
/// <param name="Selector">The element a manual issue names.</param>
/// <param name="AuditId">The audit a manual issue was recorded in.</param>
/// <param name="Assignee">The person the issue is assigned to; empty while it is unassigned.</param>
/// <param name="AiReview">For a manual issue recorded from an AI review finding, the kind of review.</param>
/// <param name="TestSessionId">
/// For a manual issue recorded from an assistive technology or user test session of its audit, that session.
/// </param>
public record IssueGroupDto(
    long Id,
    Guid? ScanId,
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    int OccurrenceCount,
    int PageCount,
    IReadOnlyList<IssuePageDto> SamplePages,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    IssueStatus Status,
    DateTimeOffset? ReopenedAt,
    IssueReview? Review,
    IssueSource Source = IssueSource.Scan,
    string? Title = null,
    string? PageUrl = null,
    string? Selector = null,
    Guid? AuditId = null,
    IssueUserDto? Assignee = null,
    IssuePriorityDto? Priority = null,
    IReadOnlyList<string>? Modes = null,
    long? TestSessionId = null,
    IReadOnlyList<string>? Rgaa = null,
    string? AiReview = null);

/// <summary>How soon an issue is worth fixing, and why (see <c>docs/issue-priority.md</c>).</summary>
/// <param name="Value">The priority as a whole number; higher is sooner.</param>
/// <param name="Version">The version of the formula it was computed with.</param>
/// <param name="Impact">The severity it counted.</param>
/// <param name="Pages">The pages it counted the issue on.</param>
/// <param name="CheckedPages">The pages the scan checked; 0 for an issue recorded from an audit.</param>
/// <param name="Shared">Found on two or more pages: one fix covers all of them.</param>
/// <param name="Level">The lowest WCAG level among its criteria; empty for a best practice.</param>
/// <param name="Groups">
/// The groups of users it affects: <c>blind</c>, <c>lowVision</c>, <c>colour</c>, <c>deaf</c>, <c>motor</c>,
/// <c>cognitive</c>, <c>seizures</c>.
/// </param>
/// <param name="Important">Found on a page that matches one of the project's important page patterns.</param>
public record IssuePriorityDto(
    int Value,
    int Version,
    string Impact,
    int Pages,
    int CheckedPages,
    bool Shared,
    string? Level,
    IReadOnlyList<string> Groups,
    bool Important)
{
    public static IssuePriorityDto From(IssuePriorityResult result) => new(
        result.Value,
        IssuePriority.Version,
        result.Impact,
        result.Pages,
        result.CheckedPages,
        result.Shared,
        result.Level,
        result.Groups,
        result.Important);
}

/// <summary>A person issues can be assigned to, or who is named in an issue's activity.</summary>
public record IssueUserDto(Guid Id, string Email);

public record IssuePageDto(long Id, string Url);

/// <summary>One issue as one scan found it, or a manual issue as it was recorded.</summary>
/// <param name="ScanId">The scan the counts, pages and elements come from; empty for a manual issue.</param>
/// <param name="Scans">The most recent scans that found the issue, newest first.</param>
/// <param name="Pages">One page of the affected pages, by address, each with its elements.</param>
/// <param name="Source">scan, or manual for an issue recorded from an audit.</param>
/// <param name="TestSessionId">For a manual issue recorded from a user test session of its audit, that session.</param>
/// <param name="AiReview">For a manual issue recorded from an AI review finding, the kind of review: <c>altText</c>, <c>links</c>, <c>headings</c> or <c>plainLanguage</c>.</param>
public record IssueDetailDto(
    long Id,
    Guid ProjectId,
    string ProjectName,
    Guid? ScanId,
    DateTimeOffset? ScanCreatedAt,
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    int OccurrenceCount,
    int PageCount,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    IssueStateDto State,
    IReadOnlyList<IssueScanDto> Scans,
    IssuePagesDto Pages,
    IssueSource Source = IssueSource.Scan,
    string? Title = null,
    string? PageUrl = null,
    string? Selector = null,
    Guid? AuditId = null,
    string? AuditName = null,
    IssuePriorityDto? Priority = null,
    IReadOnlyList<string>? Modes = null,
    long? TestSessionId = null,
    IReadOnlyList<string>? Rgaa = null,
    string? AiReview = null);

/// <summary>Where an issue stands, and how it got there.</summary>
/// <param name="StatusChangedAt">When the status or note last changed; empty while neither ever has.</param>
/// <param name="ReopenedAt">When a scan found the issue again after it had been fixed; empty otherwise.</param>
/// <param name="Review">A person's decision on a result the engine could not decide on; empty while there is none.</param>
/// <param name="History">The most recent changes, newest first.</param>
/// <param name="Assignee">The person the issue is assigned to; empty while it is unassigned.</param>
public record IssueStateDto(
    IssueStatus Status,
    string? Note,
    DateTimeOffset? StatusChangedAt,
    DateTimeOffset? ReopenedAt,
    IssueReview? Review,
    IReadOnlyList<IssueStatusChangeDto> History,
    IssueUserDto? Assignee = null);

/// <summary>One change of an issue's status, note, review decision or assignee.</summary>
/// <param name="Note">The new note when <paramref name="NoteChanged"/>; empty when the note was removed.</param>
/// <param name="Review">The new review decision when <paramref name="ReviewChanged"/>; empty when it was removed.</param>
/// <param name="Cause">
/// <c>manual</c>; a scan's <c>foundAgain</c> or <c>notFound</c>; <c>accountDisabled</c> or <c>accountDeleted</c>
/// when the assignee's account was disabled or deleted and the issue became unassigned; or <c>accessRemoved</c> when
/// the assignee can no longer work on the project because of its team.
/// </param>
/// <param name="ChangedBy">The e-mail address of the person who made the change, while the account exists.</param>
/// <param name="ScanId">The scan that made an automatic change, while it exists.</param>
/// <param name="AssignmentChanged">The assignee changed: from <paramref name="FromAssignee"/> to <paramref name="ToAssignee"/>.</param>
/// <param name="FromAssignee">The e-mail address of the person it was assigned to before; empty when unassigned or the account is gone.</param>
/// <param name="ToAssignee">The e-mail address of the person it is assigned to now; empty when unassigned or the account is gone.</param>
public record IssueStatusChangeDto(
    IssueStatus FromStatus,
    IssueStatus ToStatus,
    bool NoteChanged,
    string? Note,
    bool ReviewChanged,
    IssueReview? Review,
    IssueStatusCause Cause,
    string? ChangedBy,
    Guid? ScanId,
    DateTimeOffset ChangedAt,
    bool AssignmentChanged = false,
    string? FromAssignee = null,
    string? ToAssignee = null);

/// <summary>
/// A change of status, note or review decision: for one issue (<c>PATCH /api/issues/{id}</c>, any field) or several
/// (<c>POST /api/issues/status</c>, with <c>ids</c> and a status or a review decision).
/// </summary>
/// <param name="Status"><c>open</c>, <c>fixed</c>, <c>ignored</c> or <c>falsePositive</c>; leave out to keep it.</param>
/// <param name="Note">The new note; an empty text removes it, leaving it out keeps it.</param>
/// <param name="Review">
/// For results the engine could not decide on: <c>problem</c>, <c>notProblem</c>, <c>later</c>, or <c>pending</c> to
/// remove the decision; leave out to keep it.
/// </param>
/// <param name="Assignee">
/// The id of a member, administrator or owner to assign the issues to, or <c>none</c> to leave them unassigned; leave
/// out to keep it.
/// </param>
public record IssueStatusRequest(string? Status, string? Note, IReadOnlyList<long>? Ids, string? Review = null, string? Assignee = null)
{
    public Dictionary<string, string[]> Validate(bool requireStatus)
    {
        var errors = new Dictionary<string, string[]>();
        if (Status is null ? requireStatus && Review is null && Assignee is null : IssueQuery.ParseStatus(Status) is null)
        {
            errors["status"] = ["Use open, fixed, ignored or falsePositive."];
        }

        if (Assignee is not null && Assignee != NoAssignee && !Guid.TryParse(Assignee, out _))
        {
            errors["assignee"] = ["Use a user's id, or none."];
        }

        if (Review is not null && Review != IssueQuery.PendingReview && IssueQuery.ParseReview(Review) is null)
        {
            errors["review"] = ["Use problem, notProblem, later or pending."];
        }

        if (Note is { Length: > Issue.NoteMaxLength })
        {
            errors["note"] = [$"Enter at most {Issue.NoteMaxLength} characters."];
        }

        if (!requireStatus && Status is null && Note is null && Review is null && Assignee is null)
        {
            errors["status"] = ["Give a status, a note, a review decision, an assignee or a combination."];
        }

        return errors;
    }

    /// <summary>The <see cref="Assignee"/> value that leaves issues unassigned.</summary>
    public const string NoAssignee = "none";

    /// <param name="assignee">The checked assignee (see <c>IssueEndpoints.AssigneeAsync</c>).</param>
    public IssueChange ToChange(AssigneeChoice? assignee = null) => new(
        IssueQuery.ParseStatus(Status),
        Note,
        Review is null ? null : new ReviewDecision(IssueQuery.ParseReview(Review)),
        assignee);
}

/// <param name="Changed">Issues whose status or note changed; issues already in that state are left alone.</param>
public record IssueBulkResultDto(int Changed);

public record IssueScanDto(Guid Id, DateTimeOffset CreatedAt);

/// <param name="Total">Pages the issue is on in the scan.</param>
public record IssuePagesDto(IReadOnlyList<IssueDetailPageDto> Items, int Total, int Page, int PageSize);

public record IssueDetailPageDto(long Id, string Url, string? Title, IReadOnlyList<IssueElementDto> Elements);

/// <param name="Id">The finding; its screenshot is at <c>/api/scans/{scan}/issues/{id}/screenshot</c>.</param>
/// <param name="HasBeforeScreenshot">
/// For findings of the layout checks: the element before the page was changed is at <c>…/screenshot/before</c>.
/// </param>
/// <param name="Modes">The modes the element failed the rule in (<c>docs/display-modes.md</c>).</param>
public record IssueElementDto(
    long Id,
    string Impact,
    IReadOnlyList<string> Viewports,
    string? Selector,
    string? Html,
    bool HasScreenshot,
    ScreenshotSkip? ScreenshotSkip,
    bool HasBeforeScreenshot = false,
    IReadOnlyList<string>? Modes = null);
