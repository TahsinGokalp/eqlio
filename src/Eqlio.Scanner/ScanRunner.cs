using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner;

/// <summary>
/// Runs a queued scan: claims it, crawls it with <see cref="SiteCrawl"/> and records how it ended. A scan that completed,
/// failed or was interrupted is handed on for its alerts.
/// </summary>
/// <param name="secrets">Reads the project's sign-in details; without it a project that has them cannot be scanned.</param>
public sealed class ScanRunner(
    EqlioDbContext db,
    PageScanner scanner,
    EvidenceStore evidence,
    ILogger<ScanRunner> logger,
    IScanAlertQueue? alerts = null,
    SecretProtector? secrets = null) : IScanRunner
{
    public async Task RunAsync(Guid scanId, CancellationToken cancellationToken)
    {
        try
        {
            await RunScanAsync(scanId, cancellationToken);
        }
        finally
        {
            await QueueAlertsAsync(scanId);
        }
    }

    private async Task QueueAlertsAsync(Guid scanId)
    {
        if (alerts is null)
        {
            return;
        }

        try
        {
            var ended = await db.Scans.AsNoTracking().AnyAsync(scan => scan.Id == scanId && scan.AlertedAt == null &&
                (scan.Status == ScanStatus.Completed || scan.Status == ScanStatus.Failed || scan.Status == ScanStatus.Interrupted));
            if (ended)
            {
                alerts.ScanFinished(scanId);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not queue the alerts of scan {ScanId}", scanId);
        }
    }

    private async Task RunScanAsync(Guid scanId, CancellationToken cancellationToken)
    {
        if (!await ClaimAsync(scanId, cancellationToken))
        {
            logger.LogInformation("Scan {ScanId} is finished, cancelled or running elsewhere; nothing to do", scanId);
            return;
        }

        var scan = await db.Scans.AsNoTracking().FirstAsync(s => s.Id == scanId, cancellationToken);
        if (scan.Attempts > ScanLease.MaxAttempts)
        {
            logger.LogWarning("Scan {ScanId} was interrupted {Count} times; giving up", scanId, scan.Attempts - 1);
            await ScanStore.FinishStoppedAsync(
                db,
                scanId,
                ScanStatus.Interrupted,
                ScanProblem.Of(ScanProblemCode.Interrupted, ("count", scan.Attempts - 1)));
            return;
        }

        if (scan.Attempts > 1)
        {
            logger.LogInformation("Resuming scan {ScanId} (attempt {Attempt})", scanId, scan.Attempts);
        }

        var authentication = await db.Projects
            .AsNoTracking()
            .Where(project => project.Id == scan.ProjectId)
            .Select(project => project.Authentication)
            .FirstOrDefaultAsync(cancellationToken);
        SiteAccess? access = null;
        if (authentication is not null)
        {
            if (ReadCredentials(authentication) is not { } credentials)
            {
                logger.LogWarning("Scan {ScanId}: the project's sign-in details cannot be read", scanId);
                await ScanStore.FinishStoppedAsync(db, scanId, ScanStatus.Failed, ScanProblem.Of(ScanProblemCode.CredentialsUnreadable));
                return;
            }

            access = new SiteAccess(authentication.Origin, credentials, authentication.SignInPattern);
        }

        await using var crawl = new SiteCrawl(db, scanner, evidence, scan, logger, access);
        await crawl.RunAsync(cancellationToken);
    }

    /// <summary>The decrypted sign-in details, or null when the key ring that encrypted them is missing.</summary>
    private SiteCredentials? ReadCredentials(SiteAuthentication authentication) =>
        secrets?.TryUnprotect(authentication.Cipher, SecretProtector.SiteCredentials) is { } json &&
        SiteCredentials.FromJson(json) is { IsEmpty: false } credentials
            ? credentials
            : null;

    /// <summary>
    /// Marks the scan as running by this worker. Only a waiting scan, or a running one whose worker stopped
    /// renewing it, can be claimed, so two workers never run the same scan.
    /// </summary>
    private async Task<bool> ClaimAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var stale = now - ScanLease.StaleAfter;
        var claimed = await db.Scans
            .Where(scan => scan.Id == scanId && !scan.CancelRequested &&
                           (scan.Status == ScanStatus.Pending ||
                            (scan.Status == ScanStatus.Running && (scan.HeartbeatAt == null || scan.HeartbeatAt < stale))))
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(scan => scan.Status, ScanStatus.Running)
                    .SetProperty(scan => scan.HeartbeatAt, now)
                    .SetProperty(scan => scan.Attempts, scan => scan.Attempts + 1)
                    .SetProperty(scan => scan.StartedAt, scan => scan.StartedAt ?? now)
                    .SetProperty(scan => scan.Error, (string?)null)
                    .SetProperty(scan => scan.Problem, (ScanProblem?)null),
                cancellationToken);

        return claimed > 0;
    }
}
