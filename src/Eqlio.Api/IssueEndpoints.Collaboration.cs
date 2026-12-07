using System.Text.RegularExpressions;
using Eqlio.Api.Accounts;
using Eqlio.Api.Teams;
using Eqlio.Core.Accounts;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Teams;
using Eqlio.Core.Trackers;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>
/// Working on issues together: assigning them to a person, comments, and one activity stream of an issue's changes and
/// comments in the order they happened.
/// </summary>
public static partial class IssueEndpoints
{
    /// <summary>How many entries an issue's activity stream lists: the most recent ones.</summary>
    public const int ActivityCount = 200;

    private static void MapCollaborationEndpoints(RouteGroupBuilder issues)
    {
        issues.MapGet("/issues/assignees", Assignees)
            .WithSummary("The people issues can be assigned to: active members, administrators and owners, and team members and managers")
            .WithQuery(("project", "Only the people who may work on this project's issues"))
            .Produces<IReadOnlyList<IssueUserDto>>();
        issues.MapGet("/issues/{issueId:long}/activity", Activity)
            .WithSummary("An issue's changes and comments, oldest first")
            .Produces<IssueActivityDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapPost("/issues/{issueId:long}/comments", AddComment)
            .WithSummary("Comment on an issue; people mentioned as @address get an e-mail")
            .Produces<IssueCommentDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapPatch("/issues/{issueId:long}/comments/{commentId:long}", EditComment)
            .WithSummary("Change a comment's text (its author, administrators and owners)")
            .Produces<IssueCommentDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapDelete("/issues/{issueId:long}/comments/{commentId:long}", DeleteComment)
            .WithSummary("Delete a comment (its author, administrators and owners)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// People who can be given issues: they can sign in and change issues, in general projects through their role or
    /// in a team's projects as a member or manager of the team. Whether they may work on a given issue is checked by
    /// <see cref="AssigneeMayWorkOnAsync"/>.
    /// </summary>
    /// <remarks>The role is stored as text, so it is compared by name rather than by order.</remarks>
    private static IQueryable<EqlioUser> AssignableUsers(EqlioDbContext db) =>
        db.Users.Where(u => u.DisabledAt == null && u.InvitationHash == null && u.Email != null
            && (u.Role != UserRole.Viewer
                || db.TeamMembers.Any(m => m.UserId == u.Id && (m.Role == TeamRole.Member || m.Role == TeamRole.Manager))));

    /// <summary>
    /// The people who can be given issues. With <c>project</c>, only those who may work on that project's issues;
    /// otherwise, for a user who does not see every project, those who may work on the projects they see.
    /// </summary>
    private static async Task<IResult> Assignees(Guid? project, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var access = await context.ProjectAccessAsync();
        var people = AssignableUsers(db);
        if (project is { } projectId)
        {
            var found = await access.Filter(db.Projects).Where(p => p.Id == projectId).Select(p => new { p.TeamId }).FirstOrDefaultAsync(cancellationToken);
            if (found is null)
            {
                return Results.NotFound();
            }

            var allowed = ProjectAccess.UsersWhoCan(db, found.TeamId, UserRole.Member).Select(u => u.Id);
            people = people.Where(u => allowed.Contains(u.Id));
        }
        else if (!access.SeesAll)
        {
            var teams = access.Teams.Keys.ToList();
            people = people.Where(u => u.Role != UserRole.Viewer
                || db.TeamMembers.Any(m => m.UserId == u.Id && teams.Contains(m.TeamId) && (m.Role == TeamRole.Member || m.Role == TeamRole.Manager)));
        }

        return Results.Ok(await people
            .OrderBy(u => u.Email)
            .Select(u => new IssueUserDto(u.Id, u.Email!))
            .ToListAsync(cancellationToken));
    }

    /// <summary>
    /// Whether the chosen assignee may work on every one of these issues: for a general project's issue through their
    /// role, for a team's through their place in the team. Nobody is given an issue of a project they cannot see.
    /// </summary>
    private static async Task<bool> AssigneeMayWorkOnAsync(
        EqlioDbContext db, AssigneeChoice? assignee, IReadOnlyCollection<long> issueIds, CancellationToken cancellationToken)
    {
        if (assignee?.Value is not { } userId)
        {
            return true;
        }

        var role = await db.Users.Where(u => u.Id == userId).Select(u => u.Role).FirstAsync(cancellationToken);
        if (ProjectAccess.SeesEverything(role))
        {
            return true;
        }

        var teams = await (from issue in db.Issues
                           join project in db.Projects on issue.ProjectId equals project.Id
                           where issueIds.Contains(issue.Id)
                           select project.TeamId).Distinct().ToListAsync(cancellationToken);
        var access = await ProjectAccess.ForAsync(db, userId, role, cancellationToken);
        return teams.All(team => access.RoleIn(team) >= UserRole.Member);
    }

    private static IResult AssigneeMayNotWorkOn() => Results.ValidationProblem(new Dictionary<string, string[]>
    {
        ["assignee"] = ["This person cannot work on these issues: they are not a member of the project's team."],
    });

    /// <summary>
    /// The assignee a request names, checked: a person who can be given issues, or none. Null when the request leaves
    /// the assignee as it is; adds to <paramref name="errors"/> when it names someone who cannot be given issues.
    /// </summary>
    private static async Task<AssigneeChoice?> AssigneeAsync(
        EqlioDbContext db, string? assignee, Dictionary<string, string[]> errors, CancellationToken cancellationToken)
    {
        if (assignee is null || errors.ContainsKey("assignee"))
        {
            return null;
        }

        if (assignee == IssueStatusRequest.NoAssignee)
        {
            return new AssigneeChoice(null);
        }

        var id = Guid.Parse(assignee);
        if (!await AssignableUsers(db).AnyAsync(u => u.Id == id, cancellationToken))
        {
            errors["assignee"] = ["Issues can be assigned only to active members, administrators and owners."];
            return null;
        }

        return new AssigneeChoice(id);
    }

    /// <summary>Applies the change and queues an e-mail to the new assignee of the issues that got one.</summary>
    private static async Task<IReadOnlyList<long>> SetAndNotifyAsync(
        EqlioDbContext db, IReadOnlyCollection<long> ids, IssueChange change, Guid? userId, IIssueNotificationQueue notifications,
        IIssueTrackerQueue trackers, CancellationToken cancellationToken)
    {
        var assigned = new List<long>();
        var changed = await IssueStatusRules.SetAsync(db, ids, change, userId, cancellationToken, assigned);
        Notify(notifications, assigned, change, userId);
        TellTrackers(trackers, changed, change);
        return changed;
    }

    /// <summary>Issues a person marked as fixed are told to the trackers they were opened in.</summary>
    private static void TellTrackers(IIssueTrackerQueue trackers, IReadOnlyCollection<long> changed, IssueChange change)
    {
        if (change.Status == IssueStatus.Fixed && changed.Count > 0)
        {
            trackers.IssuesFixed(changed);
        }
    }

    /// <summary>Nobody gets an e-mail for an issue they assigned to themselves.</summary>
    private static void Notify(IIssueNotificationQueue notifications, List<long> assigned, IssueChange change, Guid? userId)
    {
        if (assigned.Count > 0 && change.Assignee?.Value is { } assignee && userId is { } actor && assignee != actor)
        {
            notifications.Assigned(assigned, assignee, actor);
        }
    }

    private static async Task<IResult> Activity(long issueId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Issues.AnyAsync(i => i.Id == issueId, cancellationToken))
        {
            return Results.NotFound();
        }

        var me = context.CurrentUser();
        var changes = await db.IssueStatusChanges.AsNoTracking()
            .Where(c => c.IssueId == issueId)
            .OrderByDescending(c => c.ChangedAt)
            .ThenByDescending(c => c.Id)
            .Take(ActivityCount)
            .Select(c => new
            {
                c.Id,
                Change = new IssueStatusChangeDto(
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
                    db.Users.Where(u => u.Id == c.ToAssigneeId).Select(u => u.Email).FirstOrDefault()),
            })
            .ToListAsync(cancellationToken);
        var comments = await CommentDtos(db, me, db.IssueComments
            .Where(c => c.IssueId == issueId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Take(ActivityCount))
            .ToListAsync(cancellationToken);

        var entries = changes
            .Select(c => new IssueActivityEntryDto("change", c.Change.ChangedAt, c.Change, null))
            .Concat(comments.Select(c => new IssueActivityEntryDto("comment", c.CreatedAt, null, c)))
            // Newest first to keep the most recent, then shown oldest first; a change and a comment at the same moment keep that order.
            .OrderByDescending(e => e.At)
            .Take(ActivityCount)
            .OrderBy(e => e.At)
            .ToList();
        var total = await db.IssueStatusChanges.CountAsync(c => c.IssueId == issueId, cancellationToken)
            + await db.IssueComments.CountAsync(c => c.IssueId == issueId, cancellationToken);
        return Results.Ok(new IssueActivityDto(entries, total, me.Role >= UserRole.Member));
    }

    private static IQueryable<IssueCommentDto> CommentDtos(EqlioDbContext db, CurrentUser me, IQueryable<IssueComment> comments) =>
        comments.AsNoTracking().Select(c => new IssueCommentDto(
            c.Id,
            c.IssueId,
            c.Body,
            db.Users.Where(u => u.Id == c.AuthorId).Select(u => u.Email).FirstOrDefault(),
            c.CreatedAt,
            c.EditedAt,
            (c.AuthorId == me.Id && me.Role >= UserRole.Member) || me.Role >= UserRole.Admin));

    private static async Task<IResult> AddComment(
        long issueId, IssueCommentRequest request, HttpContext context, EqlioDbContext db, TimeProvider time,
        IIssueNotificationQueue notifications, CancellationToken cancellationToken)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await db.Issues.AnyAsync(i => i.Id == issueId, cancellationToken))
        {
            return Results.NotFound();
        }

        var me = context.CurrentUser();
        var comment = new IssueComment
        {
            IssueId = issueId,
            AuthorId = me.Id,
            Body = request.Body!.Trim(),
            CreatedAt = time.GetUtcNow(),
        };
        db.IssueComments.Add(comment);
        await db.SaveChangesAsync(cancellationToken);

        await NotifyMentionedAsync(db, notifications, comment, [], me.Id, cancellationToken);
        var dto = await CommentDtos(db, me, db.IssueComments.Where(c => c.Id == comment.Id)).FirstAsync(cancellationToken);
        return Results.Created($"/api/issues/{issueId}/comments/{comment.Id}", dto);
    }

    private static async Task<IResult> EditComment(
        long issueId, long commentId, IssueCommentRequest request, HttpContext context, EqlioDbContext db, TimeProvider time,
        IIssueNotificationQueue notifications, CancellationToken cancellationToken)
    {
        var comment = await db.IssueComments.FirstOrDefaultAsync(c => c.Id == commentId && c.IssueId == issueId, cancellationToken);
        if (comment is null)
        {
            return Results.NotFound();
        }

        var me = context.CurrentUser();
        if (!MayChange(comment, me))
        {
            return RoleMiddleware.Forbidden();
        }

        var errors = request.Validate();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var body = request.Body!.Trim();
        if (!string.Equals(body, comment.Body, StringComparison.Ordinal))
        {
            var before = Mentions(comment.Body);
            comment.Body = body;
            comment.EditedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            // Only people the edit mentions for the first time get an e-mail.
            await NotifyMentionedAsync(db, notifications, comment, before, me.Id, cancellationToken);
        }

        return Results.Ok(await CommentDtos(db, me, db.IssueComments.Where(c => c.Id == comment.Id)).FirstAsync(cancellationToken));
    }

    private static async Task<IResult> DeleteComment(long issueId, long commentId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var comment = await db.IssueComments.FirstOrDefaultAsync(c => c.Id == commentId && c.IssueId == issueId, cancellationToken);
        if (comment is null)
        {
            return Results.NotFound();
        }

        if (!MayChange(comment, context.CurrentUser()))
        {
            return RoleMiddleware.Forbidden();
        }

        db.IssueComments.Remove(comment);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    /// <summary>A comment is changed or deleted by its author, or by an administrator or owner.</summary>
    private static bool MayChange(IssueComment comment, CurrentUser me) =>
        comment.AuthorId == me.Id || me.Role >= UserRole.Admin;

    /// <summary>
    /// Queues an e-mail to the people the comment mentions as <c>@address</c> who were not in <paramref name="before"/>:
    /// any active account of the installation, but not the author.
    /// </summary>
    private static async Task NotifyMentionedAsync(
        EqlioDbContext db, IIssueNotificationQueue notifications, IssueComment comment, IReadOnlyCollection<string> before, Guid author,
        CancellationToken cancellationToken)
    {
        var mentioned = Mentions(comment.Body).Except(before, StringComparer.Ordinal).ToArray();
        if (mentioned.Length == 0)
        {
            return;
        }

        var recipients = await db.Users
            .Where(u => u.NormalizedEmail != null && mentioned.Contains(u.NormalizedEmail) && u.DisabledAt == null && u.Id != author)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
        if (recipients.Count > 0)
        {
            notifications.Mentioned(comment.Id, recipients);
        }
    }

    /// <summary>The addresses a text mentions as <c>@name@example.org</c>, upper-cased as Identity normalises them.</summary>
    public static IReadOnlyCollection<string> Mentions(string text) =>
        [.. MentionPattern().Matches(text).Select(m => m.Groups["address"].Value.TrimEnd('.').ToUpperInvariant()).Distinct(StringComparer.Ordinal)];

    [GeneratedRegex(@"(?<![\w@])@(?<address>[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)+)")]
    private static partial Regex MentionPattern();
}

/// <summary>An issue's activity: its changes and comments, oldest first.</summary>
/// <param name="Items">The most recent entries, at most <see cref="IssueEndpoints.ActivityCount"/>, oldest first.</param>
/// <param name="Total">Every change and comment the issue has.</param>
/// <param name="CanComment">The signed-in user may write comments (members and above).</param>
public record IssueActivityDto(IReadOnlyList<IssueActivityEntryDto> Items, int Total, bool CanComment);

/// <summary>One entry: a change (<paramref name="Change"/>) or a comment (<paramref name="Comment"/>).</summary>
/// <param name="Type"><c>change</c> or <c>comment</c>.</param>
public record IssueActivityEntryDto(string Type, DateTimeOffset At, IssueStatusChangeDto? Change, IssueCommentDto? Comment);

/// <param name="Body">The text as written: plain text, never markup.</param>
/// <param name="Author">The author's e-mail address, while the account exists.</param>
/// <param name="EditedAt">When the text was last changed; empty while it never was.</param>
/// <param name="CanChange">The signed-in user may change and delete it: its author, an administrator or an owner.</param>
public record IssueCommentDto(
    long Id, long IssueId, string Body, string? Author, DateTimeOffset CreatedAt, DateTimeOffset? EditedAt, bool CanChange);

/// <param name="Body">Plain text, at most 5000 characters; mention a person as <c>@name@example.org</c>.</param>
public record IssueCommentRequest(string? Body)
{
    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();
        var length = Body?.Trim().Length ?? 0;
        if (length == 0)
        {
            errors["body"] = ["Enter a comment."];
        }
        else if (length > IssueComment.BodyMaxLength)
        {
            errors["body"] = [$"Enter at most {IssueComment.BodyMaxLength} characters."];
        }

        return errors;
    }
}
