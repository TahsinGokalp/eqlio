using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Eqlio.Worker;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Tests.Scanning;

[Collection(PostgresCollection.Name)]
public sealed class ScanRecoveryTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Scans_that_lost_their_worker_are_queued_again_and_cancelled_ones_are_closed()
    {
        await using var db = new EqlioDbContext(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(postgres.NewDatabase()).Options);
        await db.Database.MigrateAsync();

        var project = new Project
        {
            Id = Guid.CreateVersion7(),
            Name = "Example",
            BaseUrl = "https://example.com/",
            DefaultLanguage = "en",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Projects.Add(project);

        var stale = DateTimeOffset.UtcNow - ScanLease.StaleAfter - TimeSpan.FromMinutes(1);
        Scan NewScan(ScanStatus status, DateTimeOffset? heartbeat, bool cancel = false) => new()
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = "https://example.com/",
            Mode = ScanMode.Site,
            Status = status,
            HeartbeatAt = heartbeat,
            CancelRequested = cancel,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        var lost = NewScan(ScanStatus.Running, stale);
        var alive = NewScan(ScanStatus.Running, DateTimeOffset.UtcNow);
        var cancelled = NewScan(ScanStatus.Running, stale, cancel: true);
        db.Scans.AddRange(lost, alive, cancelled);
        db.ScanPages.AddRange(
            new ScanPage { ScanId = lost.Id, Url = "https://example.com/", Status = ScanPageStatus.Completed },
            new ScanPage { ScanId = lost.Id, Url = "https://example.com/a", Sequence = 1, Status = ScanPageStatus.Running },
            new ScanPage { ScanId = cancelled.Id, Url = "https://example.com/", Status = ScanPageStatus.Completed },
            new ScanPage { ScanId = cancelled.Id, Url = "https://example.com/a", Sequence = 1, Status = ScanPageStatus.Running },
            new ScanPage { ScanId = cancelled.Id, Url = "https://example.com/b", Sequence = 2 });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var jobs = new RecordingJobClient();
        var found = await ScanRecoveryService.RecoverAsync(db, jobs, NullLogger.Instance, CancellationToken.None);

        Assert.Equal(2, found);
        var queued = Assert.Single(jobs.Jobs);
        Assert.Equal(nameof(IScanRunner.RunAsync), queued.Method.Name);
        Assert.Equal(lost.Id, queued.Args[0]);

        var scans = await db.Scans.AsNoTracking().Include(s => s.Pages).ToDictionaryAsync(s => s.Id);
        Assert.Equal(ScanStatus.Pending, scans[lost.Id].Status);
        Assert.Equal([ScanPageStatus.Completed, ScanPageStatus.Queued], scans[lost.Id].Pages.OrderBy(p => p.Sequence).Select(p => p.Status));
        Assert.Equal(ScanStatus.Running, scans[alive.Id].Status);
        Assert.Equal(ScanStatus.Cancelled, scans[cancelled.Id].Status);
        Assert.Equal([ScanPageStatus.Completed, ScanPageStatus.Cancelled], scans[cancelled.Id].Pages.OrderBy(p => p.Sequence).Select(p => p.Status));
    }

    private sealed class RecordingJobClient : IBackgroundJobClient
    {
        public List<Job> Jobs { get; } = [];

        public string Create(Job job, IState state)
        {
            Jobs.Add(job);
            return Jobs.Count.ToString();
        }

        public bool ChangeState(string jobId, IState state, string expectedState) => true;
    }
}
