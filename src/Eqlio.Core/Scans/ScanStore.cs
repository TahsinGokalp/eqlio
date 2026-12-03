using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Scans;

/// <summary>State changes of a scan that the API, the scan runner and the worker's recovery share.</summary>
public static class ScanStore
{
    /// <summary>
    /// Ends a scan that did not run to the end: pages still waiting are dropped, a page being checked is marked
    /// cancelled, and pages already checked stay with their results.
    /// </summary>
    /// <returns>False when the scan no longer exists.</returns>
    public static async Task<bool> FinishStoppedAsync(EqlioDbContext db, Guid scanId, ScanStatus status, ScanProblem? problem)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        await db.ScanPages
            .Where(page => page.ScanId == scanId && page.Status == ScanPageStatus.Queued)
            .ExecuteDeleteAsync();
        await db.ScanPages
            .Where(page => page.ScanId == scanId && page.Status == ScanPageStatus.Running)
            .ExecuteUpdateAsync(set => set
                .SetProperty(page => page.Status, ScanPageStatus.Cancelled)
                .SetProperty(page => page.FinishedAt, DateTimeOffset.UtcNow));

        var updated = await db.Scans
            .Where(scan => scan.Id == scanId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(scan => scan.Status, status)
                .SetProperty(scan => scan.Error, problem == null ? null : problem.Message)
                .SetProperty(scan => scan.Problem, problem)
                .SetProperty(scan => scan.HeartbeatAt, (DateTimeOffset?)null)
                .SetProperty(scan => scan.FinishedAt, DateTimeOffset.UtcNow)
                .SetProperty(scan => scan.PageTitle, scan => db.ScanPages
                    .Where(page => page.ScanId == scanId && page.Sequence == 0)
                    .Select(page => page.Title)
                    .FirstOrDefault()));

        await transaction.CommitAsync();
        return updated > 0;
    }

    /// <summary>Puts a scan whose worker stopped back in the queue; pages being checked are checked again.</summary>
    public static async Task ReleaseAsync(EqlioDbContext db, Guid scanId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        await db.ScanPages
            .Where(page => page.ScanId == scanId && page.Status == ScanPageStatus.Running)
            .ExecuteUpdateAsync(set => set.SetProperty(page => page.Status, ScanPageStatus.Queued));
        await db.Scans
            .Where(scan => scan.Id == scanId && scan.Status == ScanStatus.Running)
            .ExecuteUpdateAsync(set => set
                .SetProperty(scan => scan.Status, ScanStatus.Pending)
                .SetProperty(scan => scan.HeartbeatAt, (DateTimeOffset?)null));

        await transaction.CommitAsync();
    }
}
