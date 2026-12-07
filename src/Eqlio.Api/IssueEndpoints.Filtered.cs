using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Trackers;
using Eqlio.Core.Scans;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>
/// A status or review change for every issue the list's filters match, on every page of the list, instead of the
/// issues chosen one by one.
/// </summary>
public static partial class IssueEndpoints
{
    /// <summary>The query parameters of the issue list that do not change which issues it holds.</summary>
    private static readonly string[] ListOnlyOptions = ["page", "pageSize", "sort", "dir", "lang"];

    /// <summary>The filters <c>POST …/status</c> takes: those of the list, without paging, order and language.</summary>
    internal static readonly (string, string)[] FilterQuery =
        [.. ApiDocumentation.IssueListQuery.Where(p => !ListOnlyOptions.Contains(p.Item1, StringComparer.Ordinal))];

    private static void MapFilteredChangeEndpoints(RouteGroupBuilder issues)
    {
        issues.MapPost("/scans/{id:guid}/issue-groups/status", UpdateScanIssues)
            .WithSummary("Change the status, review decision or assignee of every issue of the scan that matches the filters")
            .WithQuery(FilterQuery)
            .Produces<IssueFilteredResultDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        issues.MapPost("/projects/{id:guid}/issues/status", UpdateProjectIssues)
            .WithSummary("Change the status, review decision or assignee of every issue of the project that matches the filters")
            .WithQuery(FilterQuery)
            .Produces<IssueFilteredResultDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static Task<IResult> UpdateScanIssues(
        Guid id, IssueFilteredChangeRequest body, HttpRequest request, UserManager<EqlioUser> users, EqlioDbContext db,
        IIssueNotificationQueue notifications, IIssueTrackerQueue trackers, CancellationToken cancellationToken) =>
        UpdateFilteredAsync(
            body, request, users, db, notifications, trackers,
            () => db.Scans.AnyAsync(scan => scan.Id == id, cancellationToken),
            db.ScanIssues.Where(o => o.ScanId == id && o.IssueId != null),
            cancellationToken);

    private static Task<IResult> UpdateProjectIssues(
        Guid id, IssueFilteredChangeRequest body, HttpRequest request, UserManager<EqlioUser> users, EqlioDbContext db,
        IIssueNotificationQueue notifications, IIssueTrackerQueue trackers, CancellationToken cancellationToken) =>
        UpdateFilteredAsync(
            body, request, users, db, notifications, trackers,
            () => db.Projects.AnyAsync(project => project.Id == id, cancellationToken),
            db.ScanIssues.Where(o => o.Issue != null && o.Issue.ProjectId == id && o.ScanId == o.Issue.LastScanId),
            cancellationToken);

    /// <summary>
    /// Applies the change to every issue the list with these filters holds. When <see cref="IssueFilteredChangeRequest.Expected"/>
    /// is given and the filters now match a different number of issues (a scan finished, or someone else changed
    /// some), nothing is changed and the answer is 409 with the number they match now.
    /// </summary>
    private static async Task<IResult> UpdateFilteredAsync(
        IssueFilteredChangeRequest body, HttpRequest request, UserManager<EqlioUser> users, EqlioDbContext db,
        IIssueNotificationQueue notifications, IIssueTrackerQueue trackers, Func<Task<bool>> exists, IQueryable<ScanIssue> scope, CancellationToken cancellationToken)
    {
        var query = IssueQuery.Parse(request.Query, out var errors, request.HttpContext.User.UserId());
        foreach (var (key, messages) in body.Validate())
        {
            errors[key] = messages;
        }

        var assignee = await AssigneeAsync(db, body.Assignee, errors, cancellationToken);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await exists())
        {
            return Results.NotFound();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var ids = await Rows(db, query.FilterOccurrences(db, scope), query)
            .Select(row => row.IssueId)
            .ToListAsync(cancellationToken);

        if (body.Expected is { } expected && expected != ids.Count)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The filters match a different number of issues now.",
                detail: $"Expected {expected}, the filters match {ids.Count}.",
                extensions: new Dictionary<string, object?> { ["matched"] = ids.Count });
        }

        if (!await AssigneeMayWorkOnAsync(db, assignee, ids, cancellationToken))
        {
            return AssigneeMayNotWorkOn();
        }

        if (body.Review is not null &&
            await db.Issues.AnyAsync(issue => ids.Contains(issue.Id) && issue.Kind != ScanIssueKind.NeedsReview, cancellationToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["review"] = ["Only results the rule engine could not decide on take a review decision; filter with kind=needsReview."],
            });
        }

        var change = body.ToChange(assignee);
        var userId = UserId(request.HttpContext, users);
        var changed = new List<long>();
        var assigned = new List<long>();
        foreach (var batch in ids.Chunk(IssueStatusRules.MaxBulkCount))
        {
            changed.AddRange(await IssueStatusRules.SetAsync(db, batch, change, userId, cancellationToken, assigned));
            db.ChangeTracker.Clear();
        }

        await transaction.CommitAsync(cancellationToken);
        Notify(notifications, assigned, change, userId);
        TellTrackers(trackers, changed, change);
        return Results.Ok(new IssueFilteredResultDto(ids.Count, changed.Count));
    }
}

/// <summary>A change of status, note, review decision or assignee for every issue the filters in the query string match.</summary>
/// <param name="Status"><c>open</c>, <c>fixed</c>, <c>ignored</c> or <c>falsePositive</c>; leave out to keep it.</param>
/// <param name="Note">The new note; an empty text removes it, leaving it out keeps it.</param>
/// <param name="Review">
/// For results the engine could not decide on (<c>kind=needsReview</c>): <c>problem</c>, <c>notProblem</c>,
/// <c>later</c>, or <c>pending</c> to remove the decision; leave out to keep it.
/// </param>
/// <param name="Expected">
/// The number of issues the person agreed to change. When the filters match a different number, nothing changes and
/// the answer is 409; leave out to change whatever they match.
/// </param>
/// <param name="Assignee">
/// The id of a member, administrator or owner to assign the issues to, or <c>none</c> to leave them unassigned; leave
/// out to keep it.
/// </param>
public record IssueFilteredChangeRequest(string? Status, string? Note, string? Review = null, int? Expected = null, string? Assignee = null)
{
    private IssueStatusRequest AsStatusRequest() => new(Status, Note, null, Review, Assignee);

    public Dictionary<string, string[]> Validate()
    {
        var errors = AsStatusRequest().Validate(requireStatus: true);
        if (Expected is < 0)
        {
            errors["expected"] = ["Enter a whole number from 0."];
        }

        return errors;
    }

    public IssueChange ToChange(AssigneeChoice? assignee) => AsStatusRequest().ToChange(assignee);
}

/// <param name="Matched">Issues the filters matched.</param>
/// <param name="Changed">Those whose status, note or review decision changed; issues already in that state are left alone.</param>
public record IssueFilteredResultDto(int Matched, int Changed);
