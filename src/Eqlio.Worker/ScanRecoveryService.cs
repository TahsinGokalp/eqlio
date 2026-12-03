using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Worker;

/// <summary>
/// Finds scans whose worker stopped without finishing them (a crash, a killed container) and queues them again,
/// so they resume where they stopped. A scan cancelled while no worker ran it is closed here. Also removes
/// screenshots of scans that no longer exist.
/// </summary>
public sealed class ScanRecoveryService(
    IServiceScopeFactory scopes,
    EvidenceStore evidence,
    IBackgroundJobClient jobs,
    ILogger<ScanRecoveryService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
                await RecoverAsync(db, jobs, logger, stoppingToken);
                await RemoveOrphanedEvidenceAsync(db, evidence, logger, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Looking for stalled scans failed");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    public static async Task<int> RecoverAsync(
        EqlioDbContext db, IBackgroundJobClient jobs, ILogger logger, CancellationToken cancellationToken)
    {
        var stale = DateTimeOffset.UtcNow - ScanLease.StaleAfter;
        var stalled = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.Status == ScanStatus.Running && (scan.HeartbeatAt == null || scan.HeartbeatAt < stale))
            .Select(scan => new { scan.Id, scan.CancelRequested })
            .ToListAsync(cancellationToken);

        foreach (var scan in stalled)
        {
            if (scan.CancelRequested)
            {
                await ScanStore.FinishStoppedAsync(db, scan.Id, ScanStatus.Cancelled, null);
                logger.LogInformation("Closed cancelled scan {ScanId} whose worker had stopped", scan.Id);
                continue;
            }

            // Back to waiting; the job claims it again and resumes from the stored pages.
            await ScanStore.ReleaseAsync(db, scan.Id);
            jobs.Enqueue<IScanRunner>(runner => runner.RunAsync(scan.Id, CancellationToken.None));
            logger.LogWarning("Scan {ScanId} lost its worker; queued to resume", scan.Id);
        }

        return stalled.Count;
    }

    /// <summary>
    /// Deletes the screenshot directories of scans that are gone, for example when the API removed a scan while
    /// the shared storage was not mounted, or a worker wrote a file just after the scan was deleted.
    /// </summary>
    public static async Task<int> RemoveOrphanedEvidenceAsync(
        EqlioDbContext db, EvidenceStore evidence, ILogger logger, CancellationToken cancellationToken)
    {
        var stored = evidence.StoredScans();
        if (stored.Count == 0)
        {
            return 0;
        }

        var existing = new HashSet<Guid>();
        foreach (var chunk in stored.Chunk(500))
        {
            existing.UnionWith(await db.Scans.Where(scan => chunk.Contains(scan.Id)).Select(scan => scan.Id).ToListAsync(cancellationToken));
        }

        var removed = 0;
        foreach (var id in stored.Where(id => !existing.Contains(id)))
        {
            evidence.DeleteScan(id);
            removed++;
            logger.LogInformation("Removed the screenshots of deleted scan {ScanId}", id);
        }

        return removed;
    }
}
