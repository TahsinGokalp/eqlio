using System.Diagnostics;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Whole scans run by the scan runner with a real browser against <see cref="TestSite"/>.</summary>
[Collection(CrawlCollection.Name)]
public sealed class SiteCrawlTests(CrawlFixture fixture, ITestOutputHelper output)
{
    // Tests in a collection run one after another, so each starts with an empty request log.
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_sitemap_scan_visits_pages_up_to_the_limit_and_keeps_each_page_s_results()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/"), settings =>
        {
            settings.MaxPages = 5;
            settings.FollowLinks = false;
        });

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        Assert.True(result.LimitReached);
        Assert.Equal("Home", result.PageTitle);

        var visited = result.Pages.Where(p => p.Reason != ScanPageReason.Robots).OrderBy(p => p.Sequence).ToList();
        Assert.Equal(
            [Site.Url("/"), Site.Url("/s/1"), Site.Url("/s/2"), Site.Url("/s/3"), Site.Url("/s/4")],
            visited.Select(p => p.Url));
        Assert.All(visited, page => Assert.Equal(ScanPageStatus.Completed, page.Status));
        Assert.All(visited, page => Assert.Equal(200, page.HttpStatus));

        // Every sitemap page has an image without a text alternative; its issue belongs to that page.
        foreach (var page in visited.Skip(1))
        {
            Assert.Contains(result.Issues, issue => issue.PageId == page.Id && issue.RuleId == "image-alt");
            Assert.Equal($"Sitemap page {page.Url[^1]}", page.Title);
        }

        Assert.All(result.Issues, issue => Assert.NotNull(issue.PageId));
        Assert.False(Site.WasRequested("/s/6"));
        Assert.All(Site.UserAgents, agent => Assert.Contains("Eqlio/", agent));
    }

    [Fact]
    public async Task Following_links_stays_on_the_site_and_leaves_out_excluded_paths()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/"), settings =>
        {
            settings.UseSitemap = false;
            settings.MaxDepth = 2;
            settings.ExcludePatterns = ["/admin/*"];
            settings.Concurrency = 3;
        });

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        Assert.False(result.LimitReached);

        var pages = result.Pages.ToDictionary(p => p.Url[Site.Origin.Length..]);
        Assert.Equal(
            ["/", "/a", "/a/deep", "/b", "/c", "/download", "/missing", "/private/secret"],
            pages.Keys.Order(StringComparer.Ordinal));
        Assert.All(pages.Keys, path => Assert.DoesNotContain("example.org", path));

        Assert.Equal(ScanPageStatus.Completed, pages["/a"].Status);
        Assert.Equal(2, pages["/a/deep"].Depth);
        Assert.Equal(ScanPageStatus.Failed, pages["/missing"].Status);
        Assert.Equal(ScanPageReason.HttpError, pages["/missing"].Reason);
        Assert.Equal(404, pages["/missing"].HttpStatus);
        Assert.Equal(ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", 404)).Message, pages["/missing"].Problem!.Message);
        Assert.Equal(ScanPageStatus.Skipped, pages["/download"].Status);
        Assert.Equal(ScanPageReason.NotHtml, pages["/download"].Reason);
        Assert.Equal(ScanProblemCode.Download, pages["/download"].Problem!.Code);

        // Depth 2 is the last level followed: /a/deep (2) is visited, /a/deeper (3) is not.
        Assert.False(Site.WasRequested("/a/deeper"));
        Assert.False(Site.WasRequested("/admin/"));
        // The PDF is not visited as a page; it is listed as a document instead.
        Assert.Contains(await db.ScanDocuments.AsNoTracking().Where(d => d.ScanId == scan.Id).Select(d => d.Url).ToListAsync(), url => url == Site.Url("/file.pdf"));
        Assert.False(Site.WasRequested("/a?utm_source"));
    }

    [Fact]
    public async Task Paths_robots_txt_disallows_are_not_requested()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/"), settings => settings.MaxDepth = 1);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        Assert.False(Site.WasRequested("/private/"));

        var refused = result.Pages.Where(p => p.Reason == ScanPageReason.Robots).Select(p => p.Url).Order().ToList();
        Assert.Equal([Site.Url("/private/listed"), Site.Url("/private/secret")], refused);
        Assert.All(result.Pages.Where(p => p.Reason == ScanPageReason.Robots), page =>
        {
            Assert.Equal(ScanPageStatus.Skipped, page.Status);
            Assert.Equal(ScanProblemCode.RobotsDisallowed, page.Problem!.Code);
            Assert.Empty(result.Issues.Where(issue => issue.PageId == page.Id));
        });
    }

    [Fact]
    public async Task Robots_txt_can_be_ignored()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/"), settings =>
        {
            settings.RespectRobotsTxt = false;
            settings.UseSitemap = false;
            settings.MaxDepth = 1;
        });

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Contains(result.Pages, page => page.Url == Site.Url("/private/secret") && page.Status == ScanPageStatus.Completed);
    }

    [Fact]
    public async Task A_page_scan_checks_only_the_given_page()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/a"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        var page = Assert.Single(result.Pages);
        Assert.Equal(Site.Url("/a"), page.Url);
        Assert.False(Site.WasRequested("/a/deep"));
        Assert.Contains(result.Issues, issue => issue.RuleId == "image-alt");
    }

    [Fact]
    public async Task A_page_scan_of_a_missing_page_fails_with_the_reason()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/missing"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal("The page answered with HTTP status 404.", result.Error);
        Assert.Equal(ScanProblemCode.HttpStatus, result.Problem!.Code);
        Assert.Equal("404", result.Problem.Args!["status"]);
    }

    [Fact]
    public async Task A_cancelled_scan_stops_within_seconds_and_keeps_its_results()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/slow-index"), settings =>
        {
            settings.UseSitemap = false;
            settings.Concurrency = 2;
        });

        var run = fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        await using var observer = await OpenSameDatabaseAsync(db);
        await WaitUntilAsync(() => observer.ScanPages.CountAsync(p => p.ScanId == scan.Id && p.Status == ScanPageStatus.Completed), count => count >= 3);

        var requested = Stopwatch.StartNew();
        await observer.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set.SetProperty(s => s.CancelRequested, true));
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        output.WriteLine($"Stopped {requested.Elapsed.TotalSeconds:F1} s after the cancel request");
        Assert.True(requested.Elapsed < TimeSpan.FromSeconds(5));

        var result = await ReloadAsync(observer, scan.Id);
        Assert.Equal(ScanStatus.Cancelled, result.Status);
        Assert.NotNull(result.FinishedAt);
        Assert.DoesNotContain(result.Pages, page => page.Status is ScanPageStatus.Queued or ScanPageStatus.Running);

        var completed = result.Pages.Where(p => p.Status == ScanPageStatus.Completed).ToList();
        Assert.True(completed.Count >= 3);
        Assert.True(completed.Count < 31);
        Assert.All(completed.Skip(1), page => Assert.Contains(result.Issues, issue => issue.PageId == page.Id));
    }

    [Fact]
    public async Task A_worker_shutdown_hands_the_scan_back_and_the_next_run_resumes_it()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/slow-index"), settings =>
        {
            settings.UseSitemap = false;
            settings.MaxPages = 8;
            settings.Concurrency = 2;
        });

        using var shutdown = new CancellationTokenSource();
        var run = fixture.Runner(db, output).RunAsync(scan.Id, shutdown.Token);

        await using var observer = await OpenSameDatabaseAsync(db);
        await WaitUntilAsync(() => observer.ScanPages.CountAsync(p => p.ScanId == scan.Id && p.Status == ScanPageStatus.Completed), count => count >= 3);
        await shutdown.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TimeSpan.FromSeconds(10)));

        var paused = await ReloadAsync(observer, scan.Id);
        Assert.Equal(ScanStatus.Pending, paused.Status);
        Assert.DoesNotContain(paused.Pages, page => page.Status == ScanPageStatus.Running);
        var doneBefore = paused.Pages.Where(p => p.Status == ScanPageStatus.Completed).Select(p => p.Url).ToHashSet();
        var requestsBefore = Site.Requests.Count;

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var resumed = await ReloadAsync(observer, scan.Id);
        Assert.Equal(ScanStatus.Completed, resumed.Status);
        Assert.Equal(2, resumed.Attempts);
        Assert.Equal(8, resumed.Pages.Count);
        Assert.All(resumed.Pages, page => Assert.Equal(ScanPageStatus.Completed, page.Status));

        // Pages finished before the shutdown are not loaded again.
        var requestedAfter = Site.Requests.Skip(requestsBefore).ToList();
        Assert.All(doneBefore, url => Assert.DoesNotContain(url[Site.Origin.Length..], requestedAfter));
    }

    [Fact]
    public async Task A_scan_another_worker_is_running_is_left_alone()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/b"), mode: ScanMode.Page);
        await db.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.Status, ScanStatus.Running)
            .SetProperty(s => s.HeartbeatAt, DateTimeOffset.UtcNow));

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Running, result.Status);
        Assert.Empty(result.Pages);
    }

    [Fact]
    public async Task A_scan_interrupted_too_often_is_marked_as_interrupted()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/b"), mode: ScanMode.Page);
        await db.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set.SetProperty(s => s.Attempts, ScanLease.MaxAttempts));

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Interrupted, result.Status);
        Assert.Contains("interrupted", result.Error);
        Assert.Equal(ScanProblemCode.Interrupted, result.Problem!.Code);
        Assert.Equal(ScanLease.MaxAttempts.ToString(System.Globalization.CultureInfo.InvariantCulture), result.Problem.Args!["count"]);
    }

    /// <summary>Measures the worker's memory over a 50-page crawl; the numbers go into the test output.</summary>
    [Fact]
    public async Task Memory_stays_bounded_over_a_fifty_page_crawl()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/many/1"), settings =>
        {
            settings.UseSitemap = false;
            settings.MaxPages = 50;
            settings.MaxDepth = 10;
            settings.Concurrency = 2;
        });

        var samples = new List<(int Pages, long Managed, long Process, long Browser)>();
        var run = fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);
        await using (var observer = await OpenSameDatabaseAsync(db))
        {
            while (!run.IsCompleted)
            {
                var done = await observer.ScanPages.CountAsync(p => p.ScanId == scan.Id && p.Status == ScanPageStatus.Completed);
                samples.Add((done, GC.GetTotalMemory(false), Environment.WorkingSet, BrowserMemory()));
                await Task.WhenAny(run, Task.Delay(500));
            }
        }

        await run;
        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        Assert.Equal(50, result.Pages.Count(p => p.Status == ScanPageStatus.Completed));

        foreach (var group in samples.GroupBy(s => s.Pages / 10 * 10))
        {
            var peak = group.MaxBy(s => s.Process);
            output.WriteLine(
                $"{group.Key,2}+ pages: managed {peak.Managed / 1048576} MB, test process {peak.Process / 1048576} MB, browser {peak.Browser / 1048576} MB");
        }

        // The second half of the crawl should not need much more memory than the first.
        var firstHalf = samples.Where(s => s.Pages is >= 10 and < 25).Select(s => s.Browser).DefaultIfEmpty().Max();
        var secondHalf = samples.Where(s => s.Pages >= 35).Select(s => s.Browser).DefaultIfEmpty().Max();
        output.WriteLine($"Browser peak 10-24 pages: {firstHalf / 1048576} MB, 35-50 pages: {secondHalf / 1048576} MB");
        Assert.True(secondHalf < firstHalf * 2 + (100L * 1048576), "The browser's memory keeps growing during the crawl.");
    }

    /// <summary>Resident memory of all processes started by this test run (the browser and its helpers), from /proc.</summary>
    private static long BrowserMemory()
    {
        var parents = new Dictionary<int, int>();
        var resident = new Dictionary<int, long>();
        foreach (var directory in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(directory), out var pid))
            {
                continue;
            }

            try
            {
                foreach (var line in File.ReadLines(Path.Combine(directory, "status")))
                {
                    if (line.StartsWith("PPid:", StringComparison.Ordinal))
                    {
                        parents[pid] = int.Parse(line[5..].Trim());
                    }
                    else if (line.StartsWith("VmRSS:", StringComparison.Ordinal))
                    {
                        resident[pid] = long.Parse(line[6..].Trim().Split(' ')[0]) * 1024;
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The process ended meanwhile.
            }
        }

        var self = Environment.ProcessId;
        bool Descends(int pid)
        {
            for (var depth = 0; depth < 20 && parents.TryGetValue(pid, out var parent); depth++, pid = parent)
            {
                if (parent == self)
                {
                    return true;
                }
            }

            return false;
        }

        return resident.Where(entry => Descends(entry.Key)).Sum(entry => entry.Value);
    }

    private static async Task<Scan> ReloadAsync(EqlioDbContext db, Guid id)
    {
        db.ChangeTracker.Clear();
        return await db.Scans
            .AsNoTracking()
            .Include(s => s.Pages)
            .Include(s => s.Issues)
            .FirstAsync(s => s.Id == id);
    }

    private static Task<EqlioDbContext> OpenSameDatabaseAsync(EqlioDbContext db)
    {
        var connectionString = db.Database.GetConnectionString()!;
        return Task.FromResult(new EqlioDbContext(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(connectionString).Options));
    }

    private static async Task WaitUntilAsync<T>(Func<Task<T>> read, Func<T, bool> done)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(60);
        while (!done(await read()))
        {
            Assert.True(DateTime.UtcNow < deadline, "Timed out waiting for the scan.");
            await Task.Delay(100);
        }
    }
}
