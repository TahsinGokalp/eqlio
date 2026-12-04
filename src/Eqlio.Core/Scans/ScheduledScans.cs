using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Scans;

/// <summary>What happened when a project's schedule came due.</summary>
public enum ScheduledRunOutcome
{
    /// <summary>A scan was started.</summary>
    Started,

    /// <summary>No scan was started because one of the project was still waiting or running.</summary>
    Skipped,
}

/// <summary>
/// Scheduled scans run as recurring background jobs, one per project with a schedule. When one comes due, the
/// worker starts a site scan with the project's settings, unless a scan of the project is still waiting or running.
/// </summary>
public static class ScheduledScans
{
    /// <summary>The queue the recurring jobs start scans from. They take a moment, so they do not wait behind scans.</summary>
    public const string StartQueue = "schedules";

    /// <summary>
    /// The queue scheduled scans run on. Its own workers (<c>Scanner:ScheduledConcurrency</c>) limit how many run at
    /// once, so that many projects coming due together do not take every browser of the worker.
    /// </summary>
    public const string ScanQueue = "scheduled";

    public static string JobId(Guid projectId) => $"scheduled-scan-{projectId:N}";

    /// <summary>Creates, changes or removes the project's recurring job to match its schedule.</summary>
    public static void Sync(IRecurringJobManager recurring, Guid projectId, ScanSchedule? schedule)
    {
        if (schedule is null)
        {
            recurring.RemoveIfExists(JobId(projectId));
            return;
        }

        // A run missed while no worker was running is made up once when one starts again, however many were missed.
        recurring.AddOrUpdate<IScheduledScanStarter>(
            JobId(projectId),
            StartQueue,
            starter => starter.StartAsync(projectId, CancellationToken.None),
            schedule.ToCron(),
            new RecurringJobOptions { TimeZone = schedule.Zone(), MisfireHandling = MisfireHandlingMode.Relaxed });
    }

    public static void Remove(IRecurringJobManager recurring, Guid projectId) => recurring.RemoveIfExists(JobId(projectId));

    /// <summary>Queues a scan to run: a scheduled scan on its own queue, any other on the default one.</summary>
    public static void EnqueueScan(IBackgroundJobClient jobs, Guid scanId, ScanTrigger trigger)
    {
        if (trigger == ScanTrigger.Scheduled)
        {
            jobs.Enqueue<IScanRunner>(ScanQueue, runner => runner.RunAsync(scanId, CancellationToken.None));
        }
        else
        {
            jobs.Enqueue<IScanRunner>(runner => runner.RunAsync(scanId, CancellationToken.None));
        }
    }
}

/// <summary>Starts a project's scheduled scan. Run by the project's recurring job on the worker.</summary>
public interface IScheduledScanStarter
{
    /// <summary>Not retried: a failed start waits for the schedule's next run.</summary>
    [AutomaticRetry(Attempts = 0)]
    Task StartAsync(Guid projectId, CancellationToken cancellationToken);
}

public sealed class ScheduledScanStarter(
    EqlioDbContext db,
    IBackgroundJobClient jobs,
    IRecurringJobManager recurring,
    TimeProvider time,
    ILogger<ScheduledScanStarter> logger) : IScheduledScanStarter
{
    public async Task StartAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == projectId, cancellationToken);
        if (project?.Schedule is null)
        {
            // The project is gone or no longer scheduled, and its job was left behind.
            ScheduledScans.Remove(recurring, projectId);
            return;
        }

        var now = time.GetUtcNow();

        // Only one scan of a project at a time: the next run is skipped, not queued behind it.
        var active = await db.Scans
            .Where(scan => scan.ProjectId == projectId && (scan.Status == ScanStatus.Pending || scan.Status == ScanStatus.Running))
            .OrderByDescending(scan => scan.CreatedAt)
            .Select(scan => (Guid?)scan.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (active is not null)
        {
            project.ScheduleLastRunAt = now;
            project.ScheduleLastOutcome = ScheduledRunOutcome.Skipped;
            project.ScheduleLastScanId = active;
            await db.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                "Skipped the scheduled scan of project {ProjectId}: scan {ScanId} is still waiting or running", projectId, active);
            return;
        }

        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = project.BaseUrl,
            Mode = ScanMode.Site,
            Trigger = ScanTrigger.Scheduled,
            Settings = project.Settings.Copy(),
            CreatedAt = now,
        };
        db.Scans.Add(scan);
        project.ScheduleLastRunAt = now;
        project.ScheduleLastOutcome = ScheduledRunOutcome.Started;
        project.ScheduleLastScanId = scan.Id;
        await db.SaveChangesAsync(cancellationToken);

        ScheduledScans.EnqueueScan(jobs, scan.Id, ScanTrigger.Scheduled);
        logger.LogInformation("Started scheduled scan {ScanId} of project {ProjectId}", scan.Id, projectId);
    }
}
