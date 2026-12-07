using Eqlio.Core.Projects;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Eqlio.Core.Issues;

/// <summary>
/// How an issue's status changes. A person may set any status and note. Scans change it on their own in two ways:
/// <list type="bullet">
/// <item>a fixed issue that a scan finds again is open again, and <see cref="Issue.ReopenedAt"/> says so;</item>
/// <item>an open issue is fixed when a completed scan ran its rule and checked every page the issue was last found
/// on, at the same screen sizes, and found it on none of them.</item>
/// </list>
/// Ignored issues and false positives are never changed by a scan. A person also decides on issues the engine could
/// not decide on (<see cref="IssueReview"/>). Every change is recorded as an
/// <see cref="IssueStatusChange"/>.
/// </summary>
public static class IssueStatusRules
{
    /// <summary>How many issues one bulk change may touch.</summary>
    public const int MaxBulkCount = 1000;

    /// <summary>
    /// Sets the status and, when <paramref name="note"/> is not null, the note (empty removes it) of the given issues.
    /// Issues already in that state are left alone. Returns the ids of the issues that changed.
    /// </summary>
    public static Task<IReadOnlyList<long>> SetAsync(
        EqlioDbContext db,
        IReadOnlyCollection<long> issueIds,
        IssueStatus? status,
        string? note,
        Guid? userId,
        CancellationToken cancellationToken = default) =>
        SetAsync(db, issueIds, new IssueChange(status, note, null), userId, cancellationToken);

    /// <summary>
    /// Applies <paramref name="change"/> to the given issues: the status, the note (empty removes it) and the review
    /// decision, each when given. Issues already in that state are left alone. A review decision applies only to
    /// issues the engine could not decide on; deciding that one is a <see cref="IssueReview.Problem"/> turns its
    /// occurrences into violations, and taking that decision back turns them into results to review again.
    /// An assignee is set or removed without touching <see cref="Issue.StatusChangedAt"/>.
    /// Returns the ids of the issues that changed; <paramref name="assigned"/>, when given, receives those that were
    /// assigned to a (new) person.
    /// </summary>
    public static async Task<IReadOnlyList<long>> SetAsync(
        EqlioDbContext db,
        IReadOnlyCollection<long> issueIds,
        IssueChange change,
        Guid? userId,
        CancellationToken cancellationToken = default,
        List<long>? assigned = null)
    {
        var note = change.Note;
        var newNote = note is null ? null : note.Trim() is { Length: > 0 } trimmed ? trimmed : null;
        var ids = issueIds.Distinct().ToArray();
        var issues = await db.Issues.Where(issue => ids.Contains(issue.Id)).ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var changed = new List<long>();
        var confirmed = new List<long>();
        var unconfirmed = new List<long>();

        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        foreach (var issue in issues)
        {
            var toStatus = change.Status ?? issue.Status;
            var noteChanged = note is not null && !string.Equals(issue.Note, newNote, StringComparison.Ordinal);
            var reviewChanged = change.Review is { } review && issue.Kind == ScanIssueKind.NeedsReview && issue.Review != review.Value;
            var assignmentChanged = change.Assignee is { } assignee && issue.AssigneeId != assignee.Value;
            if (toStatus == issue.Status && !noteChanged && !reviewChanged && !assignmentChanged)
            {
                continue;
            }

            db.Add(new IssueStatusChange
            {
                IssueId = issue.Id,
                FromStatus = issue.Status,
                ToStatus = toStatus,
                NoteChanged = noteChanged,
                Note = noteChanged ? newNote : null,
                ReviewChanged = reviewChanged,
                Review = reviewChanged ? change.Review!.Value.Value : null,
                AssignmentChanged = assignmentChanged,
                FromAssigneeId = assignmentChanged ? issue.AssigneeId : null,
                ToAssigneeId = assignmentChanged ? change.Assignee!.Value.Value : null,
                Cause = IssueStatusCause.Manual,
                UserId = userId,
                ChangedAt = now,
            });

            var statusChanged = toStatus != issue.Status;
            if (statusChanged)
            {
                issue.ReopenedAt = null;
            }

            issue.Status = toStatus;
            if (noteChanged)
            {
                issue.Note = newNote;
            }

            if (reviewChanged)
            {
                var toReview = change.Review!.Value.Value;
                if (toReview == IssueReview.Problem)
                {
                    confirmed.Add(issue.Id);
                }
                else if (issue.Review == IssueReview.Problem)
                {
                    unconfirmed.Add(issue.Id);
                }

                issue.Review = toReview;
            }

            if (assignmentChanged)
            {
                issue.AssigneeId = change.Assignee!.Value.Value;
                if (issue.AssigneeId is not null)
                {
                    assigned?.Add(issue.Id);
                }
            }

            if (statusChanged || noteChanged || reviewChanged)
            {
                issue.StatusChangedAt = now;
            }

            changed.Add(issue.Id);
        }

        await db.SaveChangesAsync(cancellationToken);
        if (confirmed.Count > 0)
        {
            await db.ScanIssues
                .Where(o => o.IssueId != null && confirmed.Contains(o.IssueId.Value) && o.Kind == ScanIssueKind.NeedsReview)
                .ExecuteUpdateAsync(set => set.SetProperty(o => o.Kind, ScanIssueKind.Violation), cancellationToken);
        }

        if (unconfirmed.Count > 0)
        {
            await db.ScanIssues
                .Where(o => o.IssueId != null && unconfirmed.Contains(o.IssueId.Value) && o.Kind == ScanIssueKind.Violation)
                .ExecuteUpdateAsync(set => set.SetProperty(o => o.Kind, ScanIssueKind.NeedsReview), cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return changed;
    }

    /// <summary>Opens again the fixed issues among <paramref name="issueIds"/>, which scan <paramref name="scanId"/> found.</summary>
    /// <returns>How many issues were opened again.</returns>
    public static Task<int> ReopenFoundAsync(EqlioDbContext db, Guid scanId, long[] issueIds, CancellationToken cancellationToken = default) =>
        db.Database.ExecuteSqlRawAsync(
            """
            WITH reopened AS (
                UPDATE "Issues"
                SET "Status" = 'Open', "StatusChangedAt" = @now, "ReopenedAt" = @now
                WHERE "Id" = ANY(@ids) AND "Status" = 'Fixed'
                RETURNING "Id"
            )
            INSERT INTO "IssueStatusChanges" ("IssueId", "FromStatus", "ToStatus", "NoteChanged", "ReviewChanged", "Cause", "ScanId", "ChangedAt")
            SELECT "Id", 'Fixed', 'Open', FALSE, FALSE, 'FoundAgain', @scan, @now FROM reopened
            """,
            [
                new NpgsqlParameter("now", DateTimeOffset.UtcNow),
                new NpgsqlParameter("ids", issueIds),
                new NpgsqlParameter("scan", scanId),
            ],
            cancellationToken);

    /// <summary>
    /// Marks as fixed the project's open issues that completed scan <paramref name="scanId"/> did not find although
    /// it ran their rule and checked every page, at every screen size, the issue was last found on. Pages are matched
    /// by address in a normalised form (<see cref="PageAddress.Key"/>), by the address a page was queued at and the one
    /// it ended on after redirects. An issue whose rule the scan did not run, for example after the project's WCAG
    /// version or level changed, stays open, and so does an issue another scan found after this one started. Does
    /// nothing unless the scan is completed.
    /// </summary>
    /// <param name="ruleIds">The rules the scan ran.</param>
    /// <returns>How many issues were marked as fixed.</returns>
    public static async Task<int> FixMissingAsync(
        EqlioDbContext db, Guid scanId, IReadOnlyCollection<string> ruleIds, CancellationToken cancellationToken = default)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Where(s => s.Id == scanId && s.Status == ScanStatus.Completed)
            .Select(s => new { s.ProjectId, Started = s.StartedAt ?? s.CreatedAt, s.Settings, s.Mode })
            .SingleOrDefaultAsync(cancellationToken);
        var rules = ruleIds.Distinct(StringComparer.Ordinal).ToArray();
        if (scan is null || rules.Length == 0)
        {
            return 0;
        }

        var occurrences = await db.ScanIssues
            .AsNoTracking()
            .Where(o => o.Issue != null
                && o.Issue.ProjectId == scan.ProjectId
                && o.Issue.Status == IssueStatus.Open
                && o.Issue.LastScanId != null
                && o.Issue.LastScanId != scanId
                && o.Issue.LastSeenAt < scan.Started
                && rules.Contains(o.Issue.RuleId)
                && o.ScanId == o.Issue.LastScanId
                && o.PageId != null)
            .Join(db.ScanPages, o => o.PageId, page => page.Id, (o, page) => new { IssueId = o.IssueId!.Value, o.Viewports, o.Modes, page.Url, page.FinalUrl })
            .ToListAsync(cancellationToken);
        if (occurrences.Count == 0)
        {
            return 0;
        }

        var checkedPages = await db.ScanPages
            .AsNoTracking()
            .Where(page => page.ScanId == scanId && page.Status == ScanPageStatus.Completed)
            .Select(page => new { page.Url, page.FinalUrl, page.Viewports })
            .ToListAsync(cancellationToken);

        // The screen sizes each page, by its address keys, was checked at.
        var checkedAt = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var page in checkedPages)
        {
            foreach (var key in PageAddress.Keys(page.Url, page.FinalUrl))
            {
                if (!checkedAt.TryGetValue(key, out var viewports))
                {
                    checkedAt[key] = viewports = new HashSet<string>(StringComparer.Ordinal);
                }

                viewports.UnionWith(page.Viewports);
            }
        }

        // The modes every checked page was checked in: the default and the scan's extra modes, which a flow's pages
        // are not checked in. A page skipped in a mode looked the same in it, so what it showed there was checked.
        var modes = new HashSet<string>(StringComparer.Ordinal) { ProjectRules.DefaultMode };
        if (scan.Mode != ScanMode.Flow)
        {
            modes.UnionWith(scan.Settings.Modes);
        }

        var fixedIds = occurrences
            .GroupBy(o => o.IssueId)
            .Where(issue => issue.All(o => modes.IsSupersetOf(o.Modes) && PageAddress.Keys(o.Url, o.FinalUrl)
                .Any(key => checkedAt.TryGetValue(key, out var viewports) && viewports.IsSupersetOf(o.Viewports))))
            .Select(issue => issue.Key)
            .ToArray();
        if (fixedIds.Length == 0)
        {
            return 0;
        }

        // The conditions are checked again here, so a status a person or another scan changed meanwhile is kept.
        return await db.Database.ExecuteSqlRawAsync(
            """
            WITH fixed AS (
                UPDATE "Issues" AS i
                SET "Status" = 'Fixed', "StatusChangedAt" = @now, "ReopenedAt" = NULL
                WHERE i."Id" = ANY(@ids)
                  AND i."Status" = 'Open'
                  AND i."LastScanId" IS NOT NULL
                  AND i."LastScanId" <> @scan
                  AND i."LastSeenAt" < @started
                RETURNING i."Id"
            )
            INSERT INTO "IssueStatusChanges" ("IssueId", "FromStatus", "ToStatus", "NoteChanged", "ReviewChanged", "Cause", "ScanId", "ChangedAt")
            SELECT "Id", 'Open', 'Fixed', FALSE, FALSE, 'NotFound', @scan, @now FROM fixed
            """,
            [
                new NpgsqlParameter("now", DateTimeOffset.UtcNow),
                new NpgsqlParameter("ids", fixedIds),
                new NpgsqlParameter("scan", scanId),
                new NpgsqlParameter("started", scan.Started),
            ],
            cancellationToken);
    }
}

/// <summary>A change to one or more issues; each part left empty keeps what the issue has.</summary>
/// <param name="Status">The new status.</param>
/// <param name="Note">The new note; empty text removes it.</param>
/// <param name="Review">The new review decision; a value of <c>null</c> inside removes the decision.</param>
/// <param name="Assignee">The new assignee; a value of <c>null</c> inside leaves the issue unassigned.</param>
public readonly record struct IssueChange(IssueStatus? Status, string? Note, ReviewDecision? Review, AssigneeChoice? Assignee = null);

/// <summary>A person to assign, or <c>null</c> <see cref="Value"/> to leave the issue unassigned.</summary>
public readonly record struct AssigneeChoice(Guid? Value);

/// <summary>A review decision to set, or <c>null</c> <see cref="Value"/> to remove it.</summary>
public readonly record struct ReviewDecision(IssueReview? Value);

/// <summary>What happens to the issues of a person who can no longer work on them.</summary>
public static class IssueAssignments
{
    /// <summary>
    /// Leaves every issue assigned to <paramref name="userId"/> unassigned and records it on each issue with
    /// <paramref name="cause"/> and the person who made the change. Run before the account is deleted, so the record
    /// still names the person it was assigned to until the deletion empties that.
    /// </summary>
    public static async Task<int> ReleaseAsync(
        EqlioDbContext db, Guid userId, IssueStatusCause cause, Guid? actorId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var issues = await db.Issues.Where(issue => issue.AssigneeId == userId).ToListAsync(cancellationToken);
        return await ReleaseAsync(db, issues, cause, actorId, now, cancellationToken);
    }

    /// <summary>
    /// Leaves unassigned the issues whose assignee can no longer work on them because of teams: those of
    /// <paramref name="userId"/>, or every assignee's in <paramref name="projectId"/>. Each issue records it. With
    /// <paramref name="teamProjectsOnly"/>, general projects are left alone (a changed installation role keeps its
    /// assignments there, as before teams).
    /// </summary>
    public static async Task<int> ReleaseWithoutAccessAsync(
        EqlioDbContext db, Guid? userId, Guid? projectId, Guid? actorId, DateTimeOffset now, CancellationToken cancellationToken = default,
        bool teamProjectsOnly = false)
    {
        var candidates = await (from issue in db.Issues
                                join project in db.Projects on issue.ProjectId equals project.Id
                                join user in db.Users on issue.AssigneeId equals user.Id
                                where issue.AssigneeId != null
                                      && (userId == null || issue.AssigneeId == userId)
                                      && (projectId == null || issue.ProjectId == projectId)
                                      && (!teamProjectsOnly || project.TeamId != null)
                                select new { Issue = issue, project.TeamId, user.Role })
            .ToListAsync(cancellationToken);
        var released = new List<Issue>();
        var access = new Dictionary<Guid, Teams.ProjectAccess>();
        foreach (var candidate in candidates)
        {
            var assignee = candidate.Issue.AssigneeId!.Value;
            if (!access.TryGetValue(assignee, out var theirs))
            {
                access[assignee] = theirs = await Teams.ProjectAccess.ForAsync(db, assignee, candidate.Role, cancellationToken);
            }

            if (!(theirs.RoleIn(candidate.TeamId) >= Accounts.UserRole.Member))
            {
                released.Add(candidate.Issue);
            }
        }

        return await ReleaseAsync(db, released, IssueStatusCause.AccessRemoved, actorId, now, cancellationToken);
    }

    private static async Task<int> ReleaseAsync(
        EqlioDbContext db, List<Issue> issues, IssueStatusCause cause, Guid? actorId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var issue in issues)
        {
            db.Add(new IssueStatusChange
            {
                IssueId = issue.Id,
                FromStatus = issue.Status,
                ToStatus = issue.Status,
                AssignmentChanged = true,
                FromAssigneeId = issue.AssigneeId,
                Cause = cause,
                UserId = actorId,
                ChangedAt = now,
            });
            issue.AssigneeId = null;
        }

        await db.SaveChangesAsync(cancellationToken);
        return issues.Count;
    }
}
