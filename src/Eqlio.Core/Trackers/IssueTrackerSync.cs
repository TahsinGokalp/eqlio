using System.Globalization;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Trackers;

/// <summary>Hands issue tracker work to whatever runs it: the API's job server, which holds the key ring.</summary>
public interface IIssueTrackerQueue
{
    /// <summary>Makes the pending step of a link now: opening the issue, or telling that it is fixed.</summary>
    void Run(long linkId);

    void Schedule(long linkId, TimeSpan delay);

    /// <summary>Tells the trackers of these issues, which a person marked as fixed, that they are fixed.</summary>
    void IssuesFixed(IReadOnlyCollection<long> issueIds);
}

/// <summary>
/// Opens Eqlio's issues in a project's tracker and tells the tracker when they are fixed: a comment, and the issue closed
/// if so set. Every step is retried with growing delays (or after the time a rate limit asks for) up to
/// <see cref="IssueTrackerLink.MaxAttempts"/> times. A tracker issue closed by people does not change Eqlio's status; it is
/// only shown. Runs on the API's job server, which holds the key ring the tokens are encrypted with.
/// </summary>
public sealed class IssueTrackerSync(
    EqlioDbContext db,
    IssueTrackerConnectors connectors,
    SecretProtector secrets,
    IIssueTrackerQueue queue,
    AlertLinks links,
    IServiceProvider services,
    TimeProvider time,
    ILogger<IssueTrackerSync> logger)
{
    /// <summary>How many of a scan's new critical issues are opened on their own, at most.</summary>
    public const int MaxAutomaticPerScan = 50;

    /// <summary>How many issues one request may open.</summary>
    public const int MaxBulk = 100;

    private static readonly TimeSpan Lock = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LongestWait = TimeSpan.FromHours(6);

    /// <summary>The address the service is reached at: the one entered, or the public service's.</summary>
    public static Uri BaseUrl(IssueTracker tracker) => new(tracker.BaseUrl is { Length: > 0 } url ? url : DefaultUrl(tracker.Kind) ?? "https://invalid.invalid");

    /// <summary>The public service's address, for the kinds that have one.</summary>
    public static string? DefaultUrl(IssueTrackerKind kind) => kind switch
    {
        IssueTrackerKind.GitHub => GitHubConnector.DefaultUrl,
        IssueTrackerKind.GitLab => GitLabConnector.DefaultUrl,
        IssueTrackerKind.AzureDevOps => AzureDevOpsConnector.DefaultUrl,
        _ => null,
    };

    /// <summary>The connection with its token decrypted; null when the token cannot be read (the key ring was lost).</summary>
    public static TrackerConnection? Connect(IssueTracker tracker, SecretProtector secrets) =>
        secrets.TryUnprotect(tracker.TokenCipher, SecretProtector.IssueTrackerToken) is { } token
            ? new TrackerConnection(tracker.Kind, BaseUrl(tracker), tracker.Target, tracker.UserName, token, tracker.IssueType)
            : null;

    /// <summary>
    /// Adds a link for each issue that has none, and returns the new ones (not yet run). An issue that already has a link,
    /// in any state, is left alone: it is never opened twice, even when two requests ask at once.
    /// </summary>
    public static async Task<IReadOnlyList<long>> AddLinksAsync(
        EqlioDbContext db,
        IssueTracker tracker,
        IReadOnlyCollection<long> issueIds,
        bool includeScreenshot,
        bool automatic,
        Guid? userId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var added = new List<long>();
        foreach (var issueId in issueIds.Distinct())
        {
            var ids = await db.Database.SqlQueryRaw<long>(
                """
                INSERT INTO "IssueTrackerLinks" ("IssueId", "ProjectId", "TrackerId", "Kind", "Status", "IncludeScreenshot", "Automatic",
                    "CreatedById", "FixStatus", "Attempts", "NextAttemptAt", "CreatedAt", "UpdatedAt")
                SELECT i."Id", i."ProjectId", {0}, {1}, 'Pending', {2}, {3}, {4}, 'None', 0, {5}, {5}, {5}
                FROM "Issues" AS i
                WHERE i."Id" = {6} AND i."ProjectId" = {7}
                ON CONFLICT ("IssueId") DO NOTHING
                RETURNING "Id" AS "Value"
                """,
                tracker.Id, tracker.Kind.ToString(), includeScreenshot, automatic, userId, now, issueId, tracker.ProjectId)
                .ToListAsync(cancellationToken);
            added.AddRange(ids);
        }

        return added;
    }

    /// <summary>Makes the pending step of a link: opening its issue, or telling the tracker it is fixed.</summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task RunAsync(long linkId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        // Held while it runs, so two jobs never open the same issue at once.
        var claimed = await db.IssueTrackerLinks
            .Where(l => l.Id == linkId && (l.LockedUntil == null || l.LockedUntil < now) &&
                        (l.Status == TrackerLinkStatus.Pending || (l.Status == TrackerLinkStatus.Open && l.FixStatus == TrackerFixStatus.Pending)))
            .ExecuteUpdateAsync(set => set.SetProperty(l => l.LockedUntil, now + Lock), cancellationToken);
        if (claimed == 0)
        {
            return;
        }

        var link = await db.IssueTrackerLinks.FirstAsync(l => l.Id == linkId, cancellationToken);
        var opening = link.Status == TrackerLinkStatus.Pending;
        var fixNext = false;
        try
        {
            var tracker = link.TrackerId is { } trackerId
                ? await db.IssueTrackers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == trackerId, cancellationToken)
                : null;
            if (tracker is null || !tracker.Enabled)
            {
                throw new TrackerException(tracker is null ? "The project's issue tracker connection was removed." : "The project's issue tracker connection is turned off.", false);
            }

            var connection = Connect(tracker, secrets)
                ?? throw new TrackerException("The access token cannot be read (the key ring was lost); enter it again.", false);
            var connector = connectors.For(tracker.Kind);
            if (opening)
            {
                fixNext = await OpenAsync(link, tracker, connection, connector, cancellationToken);
            }
            else
            {
                await FixedAsync(link, tracker, connection, connector, cancellationToken);
            }

            link.Attempts = 0;
            link.NextAttemptAt = null;
        }
        catch (TrackerException exception)
        {
            link.Attempts++;
            link.Error = exception.Message.Length > IssueTrackerLink.ErrorMaxLength ? exception.Message[..IssueTrackerLink.ErrorMaxLength] : exception.Message;
            if (exception.Retry && link.Attempts < IssueTrackerLink.MaxAttempts)
            {
                var delay = IssueTrackerLink.RetryDelays[Math.Min(link.Attempts, IssueTrackerLink.RetryDelays.Count) - 1];
                if (exception.RetryAfter is { } asked && asked > delay)
                {
                    delay = asked < LongestWait ? asked + TimeSpan.FromSeconds(5) : LongestWait;
                }

                link.NextAttemptAt = now + delay;
                queue.Schedule(link.Id, delay);
                logger.LogInformation(
                    "Issue tracker step for issue {IssueId} failed at attempt {Attempt}; next in {Delay}: {Error}",
                    link.IssueId, link.Attempts, delay, link.Error);
            }
            else
            {
                link.NextAttemptAt = null;
                if (opening)
                {
                    link.Status = TrackerLinkStatus.Failed;
                }
                else
                {
                    link.FixStatus = TrackerFixStatus.Failed;
                }

                logger.LogWarning(
                    "Issue tracker step for issue {IssueId} failed after {Attempts} attempts: {Error}", link.IssueId, link.Attempts, link.Error);
            }
        }
        finally
        {
            link.LockedUntil = null;
            link.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(CancellationToken.None);
        }

        if (fixNext)
        {
            queue.Run(link.Id);
        }
    }

    /// <returns>Whether the issue was fixed while it waited, so the tracker is to be told next.</returns>
    private async Task<bool> OpenAsync(
        IssueTrackerLink link, IssueTracker tracker, TrackerConnection connection, IIssueTrackerConnector connector, CancellationToken cancellationToken)
    {
        var evidence = services.GetService<EvidenceStore>();
        var ticket = await TicketBuilder.BuildAsync(
            db, evidence, link.IssueId, tracker, links.PublicUrl, link.IncludeScreenshot && connector.SupportsAttachments, cancellationToken)
            ?? throw new TrackerException("The issue was deleted.", false);
        var opened = await connector.CreateAsync(connection, ticket, cancellationToken);
        link.ExternalId = opened.Id;
        link.Url = opened.Url.Length > IssueTracker.UrlMaxLength * 2 ? null : opened.Url;
        link.Status = TrackerLinkStatus.Open;
        link.ExternalClosed = false;
        link.StateCheckedAt = time.GetUtcNow();
        link.Error = opened.Warning;
        logger.LogInformation("Opened issue {IssueId} in {Kind} as {ExternalId}", link.IssueId, tracker.Kind, opened.Id);

        // Fixed while it waited to be opened: told straight away.
        if (tracker.OnFixed != IssueTrackerOnFixed.Nothing &&
            await db.Issues.AnyAsync(i => i.Id == link.IssueId && i.Status == IssueStatus.Fixed, cancellationToken))
        {
            link.FixStatus = TrackerFixStatus.Pending;
            return true;
        }

        return false;
    }

    private async Task FixedAsync(
        IssueTrackerLink link, IssueTracker tracker, TrackerConnection connection, IIssueTrackerConnector connector, CancellationToken cancellationToken)
    {
        if (tracker.OnFixed == IssueTrackerOnFixed.Nothing ||
            !await db.Issues.AnyAsync(i => i.Id == link.IssueId && i.Status == IssueStatus.Fixed, cancellationToken))
        {
            // Turned off meanwhile, or found again before the tracker was told.
            link.FixStatus = TrackerFixStatus.None;
            link.Error = null;
            return;
        }

        var comment = await FixedCommentAsync(link.IssueId, cancellationToken);
        if (tracker.OnFixed == IssueTrackerOnFixed.Close)
        {
            await connector.CloseAsync(connection, link.ExternalId!, comment, cancellationToken);
            link.ExternalClosed = true;
            link.StateCheckedAt = time.GetUtcNow();
        }
        else
        {
            await connector.CommentAsync(connection, link.ExternalId!, comment, cancellationToken);
        }

        link.FixStatus = TrackerFixStatus.Done;
        link.FixedSentAt = time.GetUtcNow();
        link.Error = null;
    }

    /// <summary>What the tracker is told: who or what found the issue fixed, with a link to it in Eqlio.</summary>
    private async Task<string> FixedCommentAsync(long issueId, CancellationToken cancellationToken)
    {
        var change = await db.IssueStatusChanges.AsNoTracking()
            .Where(c => c.IssueId == issueId && c.ToStatus == IssueStatus.Fixed)
            .OrderByDescending(c => c.ChangedAt)
            .ThenByDescending(c => c.Id)
            .Select(c => new { c.Cause, c.ScanId, c.ChangedAt })
            .FirstOrDefaultAsync(cancellationToken);
        var text = change is { Cause: IssueStatusCause.NotFound, ScanId: not null }
            ? $"Eqlio no longer finds this issue: the scan of {change.ChangedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} checked every page it was on and did not find it."
            : "This issue was marked as fixed in Eqlio.";
        return links.PublicUrl is { Length: > 0 } root ? $"{text}\n{root.TrimEnd('/')}/issues/{issueId}" : text;
    }

    /// <summary>Queues the fixed step for the given issues' open links, where the tracker wants to be told.</summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task IssuesFixedAsync(long[] issueIds, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var due = await db.IssueTrackerLinks
            .Where(l => issueIds.Contains(l.IssueId) && l.Status == TrackerLinkStatus.Open && l.FixStatus == TrackerFixStatus.None)
            .Where(l => db.Issues.Any(i => i.Id == l.IssueId && i.Status == IssueStatus.Fixed))
            .Where(l => db.IssueTrackers.Any(t => t.Id == l.TrackerId && t.Enabled && t.OnFixed != IssueTrackerOnFixed.Nothing))
            .ToListAsync(cancellationToken);
        foreach (var link in due)
        {
            link.FixStatus = TrackerFixStatus.Pending;
            link.Attempts = 0;
            link.Error = null;
            link.NextAttemptAt = now;
            link.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        foreach (var link in due)
        {
            queue.Run(link.Id);
        }
    }

    /// <summary>
    /// After a scan: issues found again are made ready to be told again when fixed later; issues the scan no longer found
    /// are told to their trackers; new critical issues are opened when the project's connection says so.
    /// </summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task ScanFinishedAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.AsNoTracking().FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken);
        if (scan is not { Status: ScanStatus.Completed })
        {
            return;
        }

        var now = time.GetUtcNow();
        await db.IssueTrackerLinks
            .Where(l => l.ProjectId == scan.ProjectId && (l.FixStatus == TrackerFixStatus.Done || l.FixStatus == TrackerFixStatus.Failed))
            .Where(l => db.Issues.Any(i => i.Id == l.IssueId && i.Status == IssueStatus.Open))
            .ExecuteUpdateAsync(set => set.SetProperty(l => l.FixStatus, TrackerFixStatus.None).SetProperty(l => l.UpdatedAt, now), cancellationToken);

        var fixedIds = await db.IssueStatusChanges
            .Where(c => c.ScanId == scanId && c.ToStatus == IssueStatus.Fixed)
            .Select(c => c.IssueId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        if (fixedIds.Length > 0)
        {
            await IssuesFixedAsync(fixedIds, cancellationToken);
        }

        var tracker = await db.IssueTrackers.AsNoTracking()
            .FirstOrDefaultAsync(t => t.ProjectId == scan.ProjectId && t.Enabled && t.AutoOpenCritical, cancellationToken);
        if (tracker is null)
        {
            return;
        }

        var critical = await db.ScanChanges
            .Where(c => c.ScanId == scanId && c.Kind == ScanChangeKind.New)
            .Where(c => db.Issues.Any(i => i.Id == c.IssueId && i.Status == IssueStatus.Open && i.Kind == ScanIssueKind.Violation))
            .Where(c => db.ScanIssues.Any(o => o.ScanId == scanId && o.IssueId == c.IssueId && o.Impact == "critical" && o.Kind == ScanIssueKind.Violation))
            .Where(c => !db.IssueTrackerLinks.Any(l => l.IssueId == c.IssueId))
            .OrderBy(c => c.IssueId)
            .Select(c => c.IssueId)
            .Take(MaxAutomaticPerScan + 1)
            .ToListAsync(cancellationToken);
        if (critical.Count > MaxAutomaticPerScan)
        {
            logger.LogWarning(
                "Scan {ScanId} found more than {Max} new critical issues; only the first {Max} are opened in the issue tracker", scanId, MaxAutomaticPerScan, MaxAutomaticPerScan);
            critical = critical.Take(MaxAutomaticPerScan).ToList();
        }

        var added = await AddLinksAsync(db, tracker, critical, includeScreenshot: false, automatic: true, userId: null, now, cancellationToken);
        foreach (var id in added)
        {
            queue.Run(id);
        }
    }

    /// <summary>Asks the tracker whether the link's issue is closed and records the answer; returns why not, if it could not.</summary>
    public async Task<string?> RefreshAsync(IssueTrackerLink link, CancellationToken cancellationToken)
    {
        if (link is not { Status: TrackerLinkStatus.Open, ExternalId: not null })
        {
            return null;
        }

        var tracker = link.TrackerId is { } trackerId
            ? await db.IssueTrackers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == trackerId, cancellationToken)
            : null;
        if (tracker is null || Connect(tracker, secrets) is not { } connection)
        {
            return tracker is null ? "The project's issue tracker connection was removed." : "The access token cannot be read (the key ring was lost); enter it again.";
        }

        try
        {
            link.ExternalClosed = await connectors.For(tracker.Kind).IsClosedAsync(connection, link.ExternalId, cancellationToken);
            link.StateCheckedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (TrackerException exception)
        {
            return exception.Message;
        }
    }
}

/// <summary>Runs issue tracker work on the alerts queue, which the API's job server works on.</summary>
public sealed class HangfireIssueTrackerQueue(IBackgroundJobClient jobs) : IIssueTrackerQueue
{
    public void Run(long linkId) =>
        jobs.Enqueue<IssueTrackerSync>(ScanAlerts.Queue, sync => sync.RunAsync(linkId, CancellationToken.None));

    public void Schedule(long linkId, TimeSpan delay) =>
        jobs.Schedule<IssueTrackerSync>(ScanAlerts.Queue, sync => sync.RunAsync(linkId, CancellationToken.None), delay);

    public void IssuesFixed(IReadOnlyCollection<long> issueIds)
    {
        if (issueIds.Count > 0)
        {
            var ids = issueIds.ToArray();
            jobs.Enqueue<IssueTrackerSync>(ScanAlerts.Queue, sync => sync.IssuesFixedAsync(ids, CancellationToken.None));
        }
    }
}
