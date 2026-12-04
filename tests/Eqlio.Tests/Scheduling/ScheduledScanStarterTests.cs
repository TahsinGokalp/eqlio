using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Hangfire;
using Hangfire.Common;
using Hangfire.PostgreSql;
using Hangfire.PostgreSql.Factories;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Tests.Scheduling;

[Collection(PostgresCollection.Name)]
public sealed class ScheduledScanStarterTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2027, 1, 11, 0, 0, 0, TimeSpan.Zero);

    private EqlioDbContext db = null!;
    private PostgreSqlStorage storage = null!;
    private readonly RecordingJobClient jobs = new();

    public async Task InitializeAsync()
    {
        QuietHangfireLogs.Use();
        var connectionString = postgres.NewDatabase();
        db = new EqlioDbContext(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(connectionString).Options);
        await db.Database.MigrateAsync();
        var options = new PostgreSqlStorageOptions();
        storage = new PostgreSqlStorage(new NpgsqlConnectionFactory(connectionString, options), options);
    }

    public async Task DisposeAsync() => await db.DisposeAsync();

    [Fact]
    public async Task Starts_a_site_scan_with_the_projects_settings_on_the_scheduled_queue()
    {
        var project = await AddProjectAsync();

        await Starter().StartAsync(project.Id, CancellationToken.None);

        var scan = await db.Scans.AsNoTracking().SingleAsync();
        Assert.Equal(ScanTrigger.Scheduled, scan.Trigger);
        Assert.Equal(ScanMode.Site, scan.Mode);
        Assert.Equal(ScanStatus.Pending, scan.Status);
        Assert.Equal(project.BaseUrl, scan.Url);
        Assert.Equal(7, scan.Settings.MaxPages);
        Assert.Equal(Now, scan.CreatedAt);

        var (job, state) = Assert.Single(jobs.Jobs);
        Assert.Equal(nameof(IScanRunner.RunAsync), job.Method.Name);
        Assert.Equal(scan.Id, job.Args[0]);
        Assert.IsType<EnqueuedState>(state);
        Assert.Equal(ScheduledScans.ScanQueue, job.Queue);

        var stored = await db.Projects.AsNoTracking().SingleAsync();
        Assert.Equal(Now, stored.ScheduleLastRunAt);
        Assert.Equal(ScheduledRunOutcome.Started, stored.ScheduleLastOutcome);
        Assert.Equal(scan.Id, stored.ScheduleLastScanId);
    }

    [Theory]
    [InlineData(ScanStatus.Pending)]
    [InlineData(ScanStatus.Running)]
    public async Task Skips_and_records_it_while_a_scan_of_the_project_waits_or_runs(ScanStatus status)
    {
        var project = await AddProjectAsync();
        var busy = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = project.BaseUrl,
            Mode = ScanMode.Site,
            Status = status,
            CreatedAt = Now.AddHours(-2),
        };
        db.Scans.Add(busy);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await Starter().StartAsync(project.Id, CancellationToken.None);

        Assert.Equal(busy.Id, (await db.Scans.AsNoTracking().SingleAsync()).Id);
        Assert.Empty(jobs.Jobs);
        var stored = await db.Projects.AsNoTracking().SingleAsync();
        Assert.Equal(Now, stored.ScheduleLastRunAt);
        Assert.Equal(ScheduledRunOutcome.Skipped, stored.ScheduleLastOutcome);
        Assert.Equal(busy.Id, stored.ScheduleLastScanId);
    }

    [Fact]
    public async Task A_finished_scan_does_not_hold_the_next_one_back()
    {
        var project = await AddProjectAsync();
        db.Scans.Add(new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = project.BaseUrl,
            Status = ScanStatus.Completed,
            CreatedAt = Now.AddDays(-1),
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await Starter().StartAsync(project.Id, CancellationToken.None);

        Assert.Equal(2, await db.Scans.CountAsync());
        Assert.Single(jobs.Jobs);
    }

    [Fact]
    public async Task A_job_left_behind_by_a_deleted_or_unscheduled_project_removes_itself()
    {
        var manager = new RecurringJobManager(storage);
        var gone = Guid.NewGuid();
        ScheduledScans.Sync(manager, gone, new ScanSchedule());
        var project = await AddProjectAsync(scheduled: false);
        ScheduledScans.Sync(manager, project.Id, new ScanSchedule());
        using (var connection = storage.GetConnection())
        {
            Assert.Equal(2, connection.GetRecurringJobs().Count);
        }

        await Starter(manager).StartAsync(gone, CancellationToken.None);
        await Starter(manager).StartAsync(project.Id, CancellationToken.None);

        Assert.Empty(await db.Scans.ToListAsync());
        Assert.Empty(jobs.Jobs);
        using (var connection = storage.GetConnection())
        {
            Assert.Empty(connection.GetRecurringJobs());
        }
    }

    private ScheduledScanStarter Starter(IRecurringJobManager? manager = null) =>
        new(db, jobs, manager ?? new RecurringJobManager(storage), new FixedTime(Now), NullLogger<ScheduledScanStarter>.Instance);

    private async Task<Project> AddProjectAsync(bool scheduled = true)
    {
        var project = new Project
        {
            Id = Guid.CreateVersion7(),
            Name = "Example",
            BaseUrl = "https://example.com/",
            DefaultLanguage = "en",
            Settings = new ScanSettings { MaxPages = 7 },
            Schedule = scheduled ? new ScanSchedule() : null,
            CreatedAt = Now.AddDays(-10),
            UpdatedAt = Now.AddDays(-10),
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return project;
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class RecordingJobClient : IBackgroundJobClient
    {
        public List<(Job Job, IState State)> Jobs { get; } = [];

        public string Create(Job job, IState state)
        {
            Jobs.Add((job, state));
            return Jobs.Count.ToString();
        }

        public bool ChangeState(string jobId, IState state, string expectedState) => true;
    }
}
