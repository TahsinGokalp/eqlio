using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Worker;

/// <summary>
/// Finds scans whose worker stopped without finishing them (a crash, a killed container) and queues them again,
/// so they resume where they stopped. A scan cancelled while no worker ran it is closed here.
/// </summary>
public sealed class ScanRecoveryService(
    IServiceScopeFactory scopes,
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
                await RecoverAsync(scope.ServiceProvider.GetRequiredService<EqlioDbContext>(), jobs, logger, stoppingToken);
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
}
