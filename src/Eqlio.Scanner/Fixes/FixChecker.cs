using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Fixes;

/// <summary>Checks a waiting fix in an isolated page (<see cref="FixCheckPage"/>) and records the outcome on it.</summary>
public sealed class FixChecker(EqlioDbContext db, PageScanner scanner, TimeProvider time, ILogger<FixChecker> logger) : IFixChecker
{
    /// <summary>How long one check may take before it is given up.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(45);

    public async Task CheckAsync(Guid fixId, CancellationToken cancellationToken)
    {
        var fix = await db.AiFixes
            .AsNoTracking()
            .Where(f => f.Id == fixId && f.CheckStatus == FixCheckStatus.Pending)
            .Select(f => new { f.RuleId, f.OriginalHtml, f.FixedHtml })
            .FirstOrDefaultAsync(cancellationToken);
        if (fix is null)
        {
            logger.LogInformation("Fix {FixId} is not waiting for a check; nothing to do", fixId);
            return;
        }

        FixCheckResult result;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            await using var context = await scanner.OpenFixCheckContextAsync();
            result = await FixCheckPage.CheckAsync(context, fix.RuleId, fix.OriginalHtml, fix.FixedHtml, timeout.Token)
                .WaitAsync(timeout.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Fix {FixId} for rule {RuleId} could not be checked", fixId, fix.RuleId);
            result = new FixCheckResult(FixCheckStatus.NotChecked, null, null);
        }

        // Only a fix still waiting is updated: the API gives up on a check that takes too long.
        await db.AiFixes
            .Where(f => f.Id == fixId && f.CheckStatus == FixCheckStatus.Pending)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(f => f.CheckStatus, result.Status)
                    .SetProperty(f => f.CheckMessage, result.Message)
                    .SetProperty(f => f.CheckEngineVersion, result.EngineVersion)
                    .SetProperty(f => f.CheckedAt, time.GetUtcNow()),
                CancellationToken.None);
    }
}
