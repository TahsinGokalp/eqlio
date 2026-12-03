using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Eqlio.Core.Issues;

/// <summary>
/// How an issue's status changes. A person may set any status and note. Scans change it on their own in two ways:
/// <list type="bullet">
/// <item>a fixed issue that a scan finds again is open again, and <see cref="Issue.ReopenedAt"/> says so;</item>
/// <item>an open issue is fixed when a completed scan checked every page the issue was last found on, at the same
/// screen sizes, and found it on none of them.</item>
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
    /// Returns the ids of the issues that changed.
    /// </summary>
    public static async Task<IReadOnlyList<long>> SetAsync(
        EqlioDbContext db,
        IReadOnlyCollection<long> issueIds,
        IssueChange change,
        Guid? userId,
        CancellationToken cancellationToken = default)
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
            if (toStatus == issue.Status && !noteChanged && !reviewChanged)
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
                Cause = IssueStatusCause.Manual,
                UserId = userId,
                ChangedAt = now,
            });

            if (toStatus != issue.Status)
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

            issue.StatusChangedAt = now;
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
    /// it checked every page, at every screen size, the issue was last found on. An issue another scan found after
    /// this one started stays open. Does nothing unless the scan is completed.
    /// </summary>
    /// <returns>How many issues were marked as fixed.</returns>
    public static Task<int> FixMissingAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken = default) =>
        db.Database.ExecuteSqlRawAsync(
            """
            WITH scan AS (
                SELECT "ProjectId", COALESCE("StartedAt", "CreatedAt") AS "Started"
                FROM "Scans"
                WHERE "Id" = @scan AND "Status" = 'Completed'
            ),
            fixed AS (
                UPDATE "Issues" AS i
                SET "Status" = 'Fixed', "StatusChangedAt" = @now, "ReopenedAt" = NULL
                FROM scan
                WHERE i."ProjectId" = scan."ProjectId"
                  AND i."Status" = 'Open'
                  AND i."LastScanId" IS NOT NULL
                  AND i."LastScanId" <> @scan
                  AND i."LastSeenAt" < scan."Started"
                  AND EXISTS (
                      SELECT 1 FROM "ScanIssues" AS o
                      WHERE o."IssueId" = i."Id" AND o."ScanId" = i."LastScanId" AND o."PageId" IS NOT NULL)
                  AND NOT EXISTS (
                      SELECT 1
                      FROM "ScanIssues" AS o
                      JOIN "ScanPages" AS found ON found."Id" = o."PageId"
                      WHERE o."IssueId" = i."Id" AND o."ScanId" = i."LastScanId"
                        AND NOT EXISTS (
                            SELECT 1 FROM "ScanPages" AS checked
                            WHERE checked."ScanId" = @scan
                              AND checked."Url" = found."Url"
                              AND checked."Status" = 'Completed'
                              AND checked."Viewports" @> o."Viewports"))
                RETURNING i."Id"
            )
            INSERT INTO "IssueStatusChanges" ("IssueId", "FromStatus", "ToStatus", "NoteChanged", "ReviewChanged", "Cause", "ScanId", "ChangedAt")
            SELECT "Id", 'Open', 'Fixed', FALSE, FALSE, 'NotFound', @scan, @now FROM fixed
            """,
            [
                new NpgsqlParameter("now", DateTimeOffset.UtcNow),
                new NpgsqlParameter("scan", scanId),
            ],
            cancellationToken);
}

/// <summary>A change to one or more issues; each part left empty keeps what the issue has.</summary>
/// <param name="Status">The new status.</param>
/// <param name="Note">The new note; empty text removes it.</param>
/// <param name="Review">The new review decision; a value of <c>null</c> inside removes the decision.</param>
public readonly record struct IssueChange(IssueStatus? Status, string? Note, ReviewDecision? Review);

/// <summary>A review decision to set, or <c>null</c> <see cref="Value"/> to remove it.</summary>
public readonly record struct ReviewDecision(IssueReview? Value);
