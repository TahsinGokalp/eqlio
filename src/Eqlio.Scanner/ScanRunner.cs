using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Flows;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Flows;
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
    SiteCredentialProtector? secrets = null) : IScanRunner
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

        var project = await db.Projects
            .AsNoTracking()
            .Where(project => project.Id == scan.ProjectId)
            .Select(project => new { project.BaseUrl, project.Authentication })
            .FirstAsync(cancellationToken);
        var authentication = project.Authentication;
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

        FlowPlan? flows = null;
        var signIn = await db.UserFlows.AsNoTracking()
            .FirstOrDefaultAsync(flow => flow.ProjectId == scan.ProjectId && flow.Kind == UserFlowKind.SignIn, cancellationToken);
        var journey = scan.Mode == ScanMode.Flow && scan.FlowId is { } flowId && flowId != signIn?.Id
            ? await db.UserFlows.AsNoTracking().FirstOrDefaultAsync(flow => flow.Id == flowId && flow.ProjectId == scan.ProjectId, cancellationToken)
            : null;
        if (scan.Mode == ScanMode.Flow && journey is null && (signIn is null || scan.FlowId != signIn.Id))
        {
            await ScanStore.FinishStoppedAsync(db, scanId, ScanStatus.Failed, ScanProblem.Of(ScanProblemCode.FlowNotFound));
            return;
        }

        if (signIn is not null || journey is not null)
        {
            if (!TryReadSecrets(signIn, out var signInSecrets) || !TryReadSecrets(journey, out var journeySecrets))
            {
                logger.LogWarning("Scan {ScanId}: the secret values of a flow cannot be read", scanId);
                await ScanStore.FinishStoppedAsync(db, scanId, ScanStatus.Failed, ScanProblem.Of(ScanProblemCode.FlowSecretsUnreadable));
                return;
            }

            flows = new FlowPlan(project.BaseUrl, signIn, signInSecrets, journey, journeySecrets);

            // The session the sign-in flow leaves is handed to every browser context through the scan's site access,
            // which also tells a page that looks signed out.
            access ??= new SiteAccess(ScanUrl.Origin(project.BaseUrl), new SiteCredentials(), null);
        }

        await using var crawl = new SiteCrawl(db, scanner, evidence, scan, logger, access, flows);
        await crawl.RunAsync(cancellationToken);
    }

    /// <summary>A flow's secret values; false when it has some that cannot be read.</summary>
    private bool TryReadSecrets(UserFlow? flow, out FlowSecrets? values)
    {
        values = null;
        if (flow?.SecretsCipher is not { } cipher)
        {
            return true;
        }

        values = secrets?.TryUnprotectFlow(cipher);
        return values is not null;
    }

    /// <summary>The decrypted sign-in details, or null when the key ring that encrypted them is missing.</summary>
    private SiteCredentials? ReadCredentials(SiteAuthentication authentication) =>
        secrets?.TryUnprotect(authentication.Cipher) is { IsEmpty: false } credentials ? credentials : null;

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
