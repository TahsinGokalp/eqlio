using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Network;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner;

public sealed class ScanRunner(EqlioDbContext db, PageScanner scanner, ILogger<ScanRunner> logger) : IScanRunner
{
    public async Task RunAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.Include(s => s.Project).FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken);
        if (scan is null)
        {
            logger.LogWarning("Scan {ScanId} no longer exists", scanId);
            return;
        }

        scan.Status = ScanStatus.Running;
        scan.StartedAt = DateTimeOffset.UtcNow;
        scan.Error = null;
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            var settings = scan.Project!.Settings;
            var result = await scanner.ScanAsync(
                scan.Url,
                ProjectRules.RuleTags(settings.WcagVersion, settings.WcagLevel),
                cancellationToken);

            scan.PageTitle = result.PageTitle;
            scan.EngineVersion = result.EngineVersion;
            scan.Issues.AddRange(result.Issues);
            scan.Status = ScanStatus.Completed;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (exception is ScanTargetBlockedException)
            {
                logger.LogWarning("Scan {ScanId} refused: {Reason}", scanId, exception.Message);
            }
            else
            {
                logger.LogError(exception, "Scan {ScanId} failed", scanId);
            }

            scan.Status = ScanStatus.Failed;
            scan.Error = exception.Message;
        }

        scan.FinishedAt = DateTimeOffset.UtcNow;
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException)
        {
            // Saving fails if the project, and with it the scan, was deleted while the scan ran.
            db.ChangeTracker.Clear();
            if (await db.Scans.AnyAsync(s => s.Id == scanId, CancellationToken.None))
            {
                throw;
            }

            logger.LogInformation("Scan {ScanId} was deleted while it ran", scanId);
        }
    }
}
