using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

/// <summary>A project's scores, issue counts and changes over time, through the API, on stored scans.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ProjectTrendApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Five_scans_give_their_scores_severity_counts_and_changes_oldest_first()
    {
        var site = await ProjectAsync();

        // 1: a critical issue on one page of two, a minor one on both.
        var first = await site.ScanAsync("/", "/about");
        site.Find(first, "/", "logo", "image-alt", "critical");
        site.Find(first, "/", "small", "link-name", "minor");
        site.Find(first, "/about", "small", "link-name", "minor");
        await site.SaveAsync(compare: true);

        // 2: the logo is fixed, a serious issue is new.
        var second = await site.ScanAsync("/", "/about");
        site.Find(second, "/", "small", "link-name", "minor");
        site.Find(second, "/about", "small", "link-name", "minor");
        site.Find(second, "/about", "menu", "button-name", "serious");
        await site.SaveAsync(compare: true);

        // 3: cancelled after the home page; it has a score but no comparison.
        var third = await site.ScanAsync("/");
        site.Find(third, "/", "small", "link-name", "minor");
        await site.SaveAsync(status: ScanStatus.Cancelled);

        // 4: the logo comes back; stored before comparisons were, so compared on request.
        var fourth = await site.ScanAsync("/", "/about");
        site.Find(fourth, "/", "logo", "image-alt", "critical");
        site.Find(fourth, "/about", "menu", "button-name", "serious");
        await site.SaveAsync();

        // 5: nothing found.
        var fifth = await site.ScanAsync("/", "/about");
        await site.SaveAsync(compare: true);

        // Not in the trend: a failed scan, and a scan that checked no page.
        var failed = await site.ScanAsync("/");
        await site.SaveAsync(status: ScanStatus.Failed);
        await site.ScanAsync([]);

        var trend = await admin.Http.GetFromJsonAsync<Trend>($"/api/projects/{site.Id}/trend");
        Assert.Equal(2, trend!.ScoreVersion);
        Assert.Equal(5, trend.Total);
        Assert.Equal([first, second, third, fourth, fifth], trend.Points.Select(p => p.ScanId));
        Assert.DoesNotContain(failed, trend.Points.Select(p => p.ScanId));

        // load 10 × 1/2 + 1 = 6 → 50; 1 + 6 × 1/2 = 4 → 60; 1 → 85; 5 + 3 = 8 → 42; 0 → 100
        Assert.Equal(new int?[] { 50, 60, 85, 42, 100 }, trend.Points.Select(p => p.Score.Value));
        Assert.All(trend.Points, p => Assert.Equal(2, p.Score.Version));
        Assert.Equal(new Counts(1, 0, 0, 1), trend.Points[0].Score.Issues);
        Assert.Equal(new Counts(0, 1, 0, 1), trend.Points[1].Score.Issues);
        Assert.Equal(new Counts(1, 1, 0, 0), trend.Points[3].Score.Issues);
        Assert.Equal(new Counts(0, 0, 0, 0), trend.Points[4].Score.Issues);
        Assert.Equal([2, 2, 1, 2, 2], trend.Points.Select(p => p.CheckedPages));
        Assert.Equal("cancelled", trend.Points[2].Status);

        Assert.Null(trend.Points[0].Changes);
        Assert.Equal(new Changes(first, 1, 0, 1), trend.Points[1].Changes);
        Assert.Null(trend.Points[2].Changes);
        Assert.Equal(new Changes(second, 0, 1, 1), trend.Points[3].Changes);
        Assert.Equal(new Changes(fourth, 0, 0, 2), trend.Points[4].Changes);

        // A range: from the second scan to the fourth, both included.
        var range = await admin.Http.GetFromJsonAsync<Trend>(
            $"/api/projects/{site.Id}/trend?from={Uri.EscapeDataString(site.CreatedAt(second).ToString("O"))}&to={Uri.EscapeDataString(site.CreatedAt(fourth).ToString("O"))}");
        Assert.Equal([second, third, fourth], range!.Points.Select(p => p.ScanId));
        Assert.Equal(3, range.Total);
    }

    [Fact]
    public async Task A_project_without_scans_has_an_empty_trend_and_wrong_requests_are_refused()
    {
        var site = await ProjectAsync();
        var trend = await admin.Http.GetFromJsonAsync<Trend>($"/api/projects/{site.Id}/trend");
        Assert.Empty(trend!.Points);
        Assert.Equal(0, trend.Total);

        var response = await admin.Http.GetAsync($"/api/projects/{site.Id}/trend?from=2026-12-02T00:00:00Z&to=2026-12-01T00:00:00Z");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("from", out _));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/trend")).StatusCode);
    }

    private async Task<TestProject> ProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return new TestProject(app, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    /// <summary>Stores scans of a project, their pages and what they found, as a worker would.</summary>
    private sealed class TestProject(EqlioApp app, Guid projectId)
    {
        private readonly Dictionary<string, long> issues = [];
        private readonly List<(Guid Scan, string Path, string Element, string Rule, string Impact)> findings = [];
        private readonly Dictionary<(Guid, string), long> pages = [];
        private readonly Dictionary<Guid, DateTimeOffset> created = [];
        private Guid lastScan;
        private DateTimeOffset clock = DateTimeOffset.UtcNow.AddDays(-10);

        public Guid Id => projectId;

        public DateTimeOffset CreatedAt(Guid scan) => created[scan];

        /// <summary>A completed scan of the whole site that checked pages at these paths on wide screens.</summary>
        public async Task<Guid> ScanAsync(params string[] paths)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            clock = clock.AddDays(1);
            var scan = new Scan
            {
                Id = Guid.CreateVersion7(),
                ProjectId = projectId,
                Url = "https://example.com/",
                Mode = ScanMode.Site,
                Status = ScanStatus.Completed,
                CreatedAt = clock,
                StartedAt = clock,
                FinishedAt = clock,
            };
            db.Scans.Add(scan);
            var added = paths.Select(path => (Path: path, Entity: new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://example.com" + path,
                Status = ScanPageStatus.Completed,
                Viewports = ["desktop"],
            })).ToList();
            db.ScanPages.AddRange(added.Select(page => page.Entity));
            await db.SaveChangesAsync();
            foreach (var (path, entity) in added)
            {
                pages[(scan.Id, path)] = entity.Id;
            }

            created[scan.Id] = clock;
            lastScan = scan.Id;
            return scan.Id;
        }

        public void Find(Guid scan, string path, string element, string rule, string impact) =>
            findings.Add((scan, path, element, rule, impact));

        /// <summary>Stores the latest scan's findings; with <paramref name="compare"/>, also its comparison, as a worker does when it completes.</summary>
        public async Task SaveAsync(bool compare = false, ScanStatus? status = null)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            foreach (var finding in findings)
            {
                if (!issues.TryGetValue(finding.Element, out var issueId))
                {
                    var fingerprint = IssueFingerprint.Compute(finding.Rule, finding.Element, null);
                    var issue = new Issue
                    {
                        ProjectId = projectId,
                        Fingerprint = fingerprint.Fingerprint,
                        Signature = fingerprint.Signature,
                        RuleId = finding.Rule,
                        FirstSeenAt = clock,
                        LastSeenAt = clock,
                        LastScanId = finding.Scan,
                    };
                    db.Issues.Add(issue);
                    await db.SaveChangesAsync();
                    issues[finding.Element] = issueId = issue.Id;
                }

                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = finding.Scan,
                    PageId = pages[(finding.Scan, finding.Path)],
                    IssueId = issueId,
                    RuleId = finding.Rule,
                    Impact = finding.Impact,
                    Help = "Help for " + finding.Rule,
                    Viewports = ["desktop"],
                    Selector = finding.Element,
                    Tags = ["wcag2a", "wcag111"],
                });
            }

            findings.Clear();
            await db.SaveChangesAsync();
            if (status is { } newStatus)
            {
                await db.Scans.Where(s => s.Id == lastScan).ExecuteUpdateAsync(set => set.SetProperty(s => s.Status, newStatus));
            }

            if (compare)
            {
                await ScanComparison.StoreAsync(db, lastScan);
            }
        }
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Counts(int Critical, int Serious, int Moderate, int Minor);

    private sealed record Score(int? Value, int Version, Counts Issues);

    private sealed record Changes(Guid? ComparedScanId, int New, int Reopened, int Fixed);

    private sealed record Point(Guid ScanId, DateTimeOffset CreatedAt, string Status, string Mode, int CheckedPages, Score Score, Changes? Changes);

    private sealed record Trend(int ScoreVersion, int Total, List<Point> Points);
}
