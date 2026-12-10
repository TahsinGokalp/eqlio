using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Retention;

/// <summary>The nightly clean-up that applies the retention rules and the audit log's retention period. Run by a recurring job on the worker.</summary>
public interface IRetentionJob
{
    /// <summary>Not retried: what is left is removed the next night.</summary>
    [AutomaticRetry(Attempts = 0)]
    Task RunAsync(CancellationToken cancellationToken);
}

public sealed class RetentionJob(
    EqlioDbContext db, EvidenceStore evidence, TimeProvider time, ILogger<RetentionJob> logger) : IRetentionJob
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var counts = await DataCleanup.ApplyRetentionAsync(db, evidence, time.GetUtcNow(), cancellationToken);
        logger.LogInformation(
            "Retention clean-up removed the results of {Scans} scans: {Pages} pages, {Findings} findings, {Reports} reports, {Files} files ({Bytes} bytes)",
            counts.Scans, counts.Pages, counts.Findings, counts.Reports, counts.Files, counts.Bytes);

        var entries = await AuditLog.AuditLogRetention.PruneAsync(db, time.GetUtcNow(), cancellationToken);
        logger.LogInformation("Audit log clean-up removed {Entries} entries past the retention period", entries);

        var conversations = await Ai.Assistant.AssistantRetention.PruneAsync(db, time.GetUtcNow(), cancellationToken);
        logger.LogInformation("Assistant clean-up removed {Conversations} conversations past the retention period", conversations);
    }
}

public static class RetentionSchedule
{
    public const string JobId = "data-retention";

    /// <summary>Every night at 03:30 UTC, unless <c>Retention:Schedule</c> gives another cron expression.</summary>
    public const string DefaultCron = "30 3 * * *";

    /// <summary>Creates or updates the nightly clean-up job.</summary>
    public static void Register(IRecurringJobManager recurring, IConfiguration configuration)
    {
        var cron = configuration["Retention:Schedule"] is { Length: > 0 } configured ? configured : DefaultCron;
        recurring.AddOrUpdate<IRetentionJob>(
            JobId,
            ScheduledScans.StartQueue,
            job => job.RunAsync(CancellationToken.None),
            cron,
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc, MisfireHandling = MisfireHandlingMode.Relaxed });
    }
}
