using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Network;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner;

public sealed class ScanRunner(EqlioDbContext db, PageScanner scanner, ILogger<ScanRunner> logger) : IScanRunner
{
    public async Task RunAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.FindAsync([scanId], cancellationToken);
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
            var result = await scanner.ScanAsync(scan.Url, cancellationToken);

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
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
