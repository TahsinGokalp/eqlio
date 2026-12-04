using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Hangfire;
using Hangfire.Client;
using Hangfire.Common;
using Hangfire.PostgreSql;
using Hangfire.PostgreSql.Factories;
using Hangfire.Server;
using Hangfire.Storage;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Tests.Scheduling;

/// <summary>
/// Runs the background job library's own recurring job scheduler against a clock the test moves, and checks when
/// a project's schedule starts its job: daily, weekly and monthly, in several time zones and across summer time.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class ScheduleTimingTests(PostgresFixture postgres) : IAsyncLifetime
{
    private PostgreSqlStorage storage = null!;
    private DateTime now;

    public async Task InitializeAsync()
    {
        QuietHangfireLogs.Use();
        var connectionString = postgres.NewDatabase();
        await using (var db = new EqlioDbContext(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(connectionString).Options))
        {
            await db.Database.MigrateAsync();
        }

        var options = new PostgreSqlStorageOptions();
        storage = new PostgreSqlStorage(new NpgsqlConnectionFactory(connectionString, options), options);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void Schedules_become_cron_expressions()
    {
        Assert.Equal("0 3 * * *", new ScanSchedule { Frequency = "daily", Time = "03:00" }.ToCron());
        Assert.Equal("30 9 * * 1,4", new ScanSchedule { Frequency = "weekly", Days = ["monday", "thursday"], Time = "09:30" }.ToCron());
        Assert.Equal("5 22 * * 0", new ScanSchedule { Frequency = "weekly", Days = ["sunday"], Time = "22:05" }.ToCron());
        Assert.Equal("0 1 15 * *", new ScanSchedule { Frequency = "monthly", DayOfMonth = 15, Time = "01:00" }.ToCron());
        Assert.Equal("0 22 L * *", new ScanSchedule { Frequency = "monthly", DayOfMonth = 0, Time = "22:00" }.ToCron());
    }

    [Fact]
    public async Task Daily_runs_at_the_time_in_its_time_zone()
    {
        // Istanbul is three hours ahead of UTC all year.
        var schedule = new ScanSchedule { Frequency = "daily", Time = "03:00", TimeZone = "Europe/Istanbul" };
        await ExpectRunsAsync(schedule, Utc(2027, 1, 10, 12, 0), Utc(2027, 1, 11, 0, 0), Utc(2027, 1, 12, 0, 0), Utc(2027, 1, 13, 0, 0));
    }

    [Fact]
    public async Task Weekly_runs_on_the_chosen_days_only()
    {
        // 2027-01-11 is a Monday; New York is five hours behind UTC in winter.
        var schedule = new ScanSchedule { Frequency = "weekly", Days = ["monday", "thursday"], Time = "09:30", TimeZone = "America/New_York" };
        await ExpectRunsAsync(schedule, Utc(2027, 1, 9, 0, 0), Utc(2027, 1, 11, 14, 30), Utc(2027, 1, 14, 14, 30), Utc(2027, 1, 18, 14, 30));
    }

    [Fact]
    public async Task Monthly_runs_on_the_day_and_on_the_last_day_of_short_months()
    {
        var fifteenth = new ScanSchedule { Frequency = "monthly", DayOfMonth = 15, Time = "01:00", TimeZone = "UTC" };
        await ExpectRunsAsync(fifteenth, Utc(2027, 1, 20, 0, 0), Utc(2027, 2, 15, 1, 0), Utc(2027, 3, 15, 1, 0));

        var last = new ScanSchedule { Frequency = "monthly", DayOfMonth = 0, Time = "22:00", TimeZone = "UTC" };
        await ExpectRunsAsync(last, Utc(2027, 2, 10, 0, 0), Utc(2027, 2, 28, 22, 0), Utc(2027, 3, 31, 22, 0), Utc(2027, 4, 30, 22, 0));
    }

    [Fact]
    public async Task Summer_time_skips_no_run_and_runs_none_twice()
    {
        // Berlin moves from 02:00 to 03:00 on 2027-03-28: 02:30 does not happen that day and the run is at 03:00 (01:00 UTC).
        var spring = new ScanSchedule { Frequency = "daily", Time = "02:30", TimeZone = "Europe/Berlin" };
        await ExpectRunsAsync(spring, Utc(2027, 3, 27, 12, 0), Utc(2027, 3, 28, 1, 0), Utc(2027, 3, 29, 0, 30));

        // On 2027-10-31 the clocks go back from 03:00 to 02:00: 02:30 happens twice and the run is the first time only.
        var autumn = new ScanSchedule { Frequency = "daily", Time = "02:30", TimeZone = "Europe/Berlin" };
        await ExpectRunsAsync(autumn, Utc(2027, 10, 30, 12, 0), Utc(2027, 10, 31, 0, 30), Utc(2027, 11, 1, 1, 30));

        // A time away from the change keeps its local time on both sides of it.
        var evening = new ScanSchedule { Frequency = "daily", Time = "20:00", TimeZone = "Europe/Berlin" };
        await ExpectRunsAsync(evening, Utc(2027, 3, 27, 12, 0), Utc(2027, 3, 27, 19, 0), Utc(2027, 3, 28, 18, 0));
    }

    [Fact]
    public async Task Runs_missed_while_no_worker_ran_are_made_up_once()
    {
        var projectId = Guid.NewGuid();
        var schedule = new ScanSchedule { Frequency = "daily", Time = "03:00", TimeZone = "UTC" };
        now = Utc(2027, 5, 1, 12, 0);
        ScheduledScans.Sync(Manager(), projectId, schedule);

        // The worker was stopped for three days and more; three runs came due meanwhile.
        now = Utc(2027, 5, 4, 23, 0);
        Tick();
        Assert.Equal(1, Started());

        // Nothing more until the next one.
        now = Utc(2027, 5, 5, 2, 59);
        Tick();
        Assert.Equal(1, Started());
        now = Utc(2027, 5, 5, 3, 0);
        Tick();
        Assert.Equal(2, Started());
    }

    [Fact]
    public async Task A_changed_schedule_counts_from_the_change_and_a_removed_one_stops()
    {
        var projectId = Guid.NewGuid();
        now = Utc(2027, 6, 1, 12, 0);
        ScheduledScans.Sync(Manager(), projectId, new ScanSchedule { Frequency = "daily", Time = "13:00", TimeZone = "UTC" });

        now = Utc(2027, 6, 1, 12, 30);
        ScheduledScans.Sync(Manager(), projectId, new ScanSchedule { Frequency = "daily", Time = "18:00", TimeZone = "UTC" });

        now = Utc(2027, 6, 1, 17, 59);
        Tick();
        Assert.Equal(0, Started());
        now = Utc(2027, 6, 1, 18, 0);
        Tick();
        Assert.Equal(1, Started());

        ScheduledScans.Remove(Manager(), projectId);
        now = Utc(2027, 6, 3, 0, 0);
        Tick();
        Assert.Equal(1, Started());
        using var connection = storage.GetConnection();
        Assert.Empty(connection.GetRecurringJobs());
    }

    /// <summary>
    /// Sets the schedule up at <paramref name="start"/> and checks that the job starts at each expected time, not
    /// a minute before, and once only.
    /// </summary>
    private async Task ExpectRunsAsync(ScanSchedule schedule, DateTime start, params DateTime[] expected)
    {
        var projectId = Guid.NewGuid();
        now = start;
        ScheduledScans.Sync(Manager(), projectId, schedule);
        var before = Started();

        var next = new DateTimeOffset(start, TimeSpan.Zero);
        for (var i = 0; i < expected.Length; i++)
        {
            // The schedule's own reckoning, which the interface shows, agrees with the scheduler.
            next = schedule.NextRunAfter(next)!.Value;
            Assert.Equal(expected[i], next.UtcDateTime);

            now = expected[i].AddMinutes(-1);
            Tick();
            Assert.Equal(before + i, Started());

            now = expected[i];
            Tick();
            Assert.Equal(before + i + 1, Started());

            now = expected[i].AddMinutes(1);
            Tick();
            Assert.Equal(before + i + 1, Started());
        }

        ScheduledScans.Remove(Manager(), projectId);
        await Task.CompletedTask;
    }

    private RecurringJobManager Manager() =>
        new(storage, JobFilterProviders.Providers, new DefaultTimeZoneResolver(), () => now);

    /// <summary>One pass of the recurring job scheduler at the test's clock.</summary>
    private void Tick()
    {
        var scheduler = new RecurringJobScheduler(
            new BackgroundJobFactory(JobFilterProviders.Providers),
            TimeSpan.FromMilliseconds(1),
            new DefaultTimeZoneResolver(),
            () => now);
        using var stop = new CancellationTokenSource();
        var context = new BackgroundProcessContext(
            "test", storage, new Dictionary<string, object>(), Guid.NewGuid(), stop.Token, stop.Token, stop.Token);
        scheduler.Execute(context);
    }

    /// <summary>Jobs the schedules have started so far.</summary>
    private int Started() =>
        (int)storage.GetMonitoringApi().EnqueuedCount(ScheduledScans.StartQueue);

    private static DateTime Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, DateTimeKind.Utc);
}
