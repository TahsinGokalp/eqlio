using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Retention;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

/// <summary>Retention rules, the clean-up and the removal of scan data, on stored scans with files.</summary>
[Collection(PostgresCollection.Name)]
public sealed class RetentionTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly byte[] Image = [.. "RIFF\0\0\0\0WEBPVP8 "u8.ToArray(), 1, 2, 3, 4];

    private EqlioApp app = null!;
    private TestClient admin = null!;
    private EvidenceStore evidence = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
        evidence = new EvidenceStore(app.StoragePath);
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task The_rule_removes_old_results_and_files_and_keeps_trend_issues_and_the_latest_scan()
    {
        var site = await ProjectAsync();

        // Four scans 40, 30, 20 and 10 days ago. The logo issue is fixed after the first; the link issue stays.
        var first = await site.ScanAsync(40, ("/", "logo", "image-alt", "critical"), ("/", "link", "link-name", "minor"), ("/about", "link", "link-name", "minor"));
        var second = await site.ScanAsync(30, ("/", "link", "link-name", "minor"), ("/about", "menu", "button-name", "serious"));
        var third = await site.ScanAsync(20, ("/", "link", "link-name", "minor"));
        var fourth = await site.ScanAsync(10, ("/", "link", "link-name", "minor"));
        await site.ReportAsync(first);

        var trendBefore = await TrendAsync(site.Id);
        var issuesBefore = await IssueIdsAsync(site.Id);
        Assert.Equal(3, issuesBefore.Count);
        var listBefore = await admin.Http.GetFromJsonAsync<List<ScanRow>>($"/api/projects/{site.Id}/scans");

        // Keep the latest two scans, and none older than 25 days: the first two lose their results.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/storage/retention", new { keepScans = 2, keepDays = 25 })).StatusCode);
        var counts = await (await admin.PostAsync("/api/storage/clean-up", null)).Content.ReadFromJsonAsync<Counts>();
        Assert.Equal(2, counts!.Scans);
        Assert.Equal(1, counts.Reports);
        Assert.True(counts.Files >= 6);
        Assert.True(counts.Bytes > 0);

        Assert.False(Directory.Exists(ScanDirectory(first)));
        Assert.False(Directory.Exists(ScanDirectory(second)));
        Assert.True(evidence.ScanSize(third) > 0);
        Assert.True(evidence.ScanSize(fourth) > 0);

        // The trend is the same: scores, counted issues, checked pages and changes.
        var trendAfter = await TrendAsync(site.Id);
        Assert.Equal(trendBefore.GetRawText(), trendAfter.GetRawText());

        // The scan lists keep the counts and score, and say the results were removed.
        var listAfter = await admin.Http.GetFromJsonAsync<List<ScanRow>>($"/api/projects/{site.Id}/scans");
        foreach (var scan in listBefore!)
        {
            var after = Assert.Single(listAfter!, row => row.Id == scan.Id);
            Assert.Equal(scan with { PrunedAt = after.PrunedAt }, after);
            Assert.Equal(scan.Id == first || scan.Id == second, after.PrunedAt is not null);
        }

        // Every issue is still listed and can be opened; the fixed logo keeps its last finding, without a screenshot.
        Assert.Equal(issuesBefore, await IssueIdsAsync(site.Id));
        foreach (var issue in issuesBefore)
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync($"/api/issues/{issue}")).StatusCode);
        }

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var kept = await db.ScanIssues.Where(o => o.ScanId == first).ToListAsync();
            Assert.Equal("image-alt", Assert.Single(kept).RuleId);
            Assert.Null(kept[0].ScreenshotPath);
            Assert.Single(await db.ScanPages.Where(p => p.ScanId == first).ToListAsync());
            // The menu issue was last found by the second scan; the link issue, found since, keeps none here.
            Assert.Equal("button-name", Assert.Single(await db.ScanIssues.Where(o => o.ScanId == second).ToListAsync()).RuleId);
            Assert.Equal("https://example.com/about", Assert.Single(await db.ScanPages.Where(p => p.ScanId == second).ToListAsync()).Url);
            Assert.Empty(await db.ScanPageInventories.Where(i => db.ScanPages.Any(p => p.Id == i.PageId && p.ScanId == second)).ToListAsync());
            Assert.Empty(await db.ScanReports.Where(r => r.ScanId == first).ToListAsync());
            Assert.Equal(4, await db.Scans.CountAsync(s => s.ProjectId == site.Id));
            Assert.Equal(1, await db.CleanupRecords.CountAsync(r => r.Kind == CleanupKind.Retention && r.ProjectId == site.Id && r.Scans == 2));
        }

        await AssertNoOrphanedFilesAsync();

        // Running it again removes nothing more.
        Assert.Equal(0, (await (await admin.PostAsync("/api/storage/clean-up", null)).Content.ReadFromJsonAsync<Counts>())!.Scans);
    }

    [Fact]
    public async Task The_latest_completed_scan_is_kept_and_a_project_rule_overrides_the_installation()
    {
        var kept = await ProjectAsync();
        var keptScans = new[]
        {
            await kept.ScanAsync(50, ("/", "logo", "image-alt", "critical")),
            await kept.ScanAsync(40, ("/", "logo", "image-alt", "critical")),
        };
        var other = await ProjectAsync();
        var otherOld = await other.ScanAsync(50, ("/", "logo", "image-alt", "critical"));
        var otherLatest = await other.ScanAsync(40, ("/", "logo", "image-alt", "critical"));

        // The installation keeps 7 days; the first project keeps everything.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/storage/retention", new { keepDays = 7 })).StatusCode);
        var own = await admin.PutAsync($"/api/projects/{kept.Id}/retention", new { followInstallation = false });
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);

        await admin.PostAsync("/api/storage/clean-up", null);
        Assert.All(keptScans, scan => Assert.True(evidence.ScanSize(scan) > 0));

        // In the other project everything is older than 7 days, but the latest completed scan stays.
        Assert.False(Directory.Exists(ScanDirectory(otherOld)));
        Assert.True(evidence.ScanSize(otherLatest) > 0);

        var storage = await admin.Http.GetFromJsonAsync<JsonElement>("/api/storage");
        Assert.Equal(7, storage.GetProperty("retention").GetProperty("keepDays").GetInt32());
        Assert.Equal(JsonValueKind.Null, storage.GetProperty("retention").GetProperty("keepScans").ValueKind);
        Assert.True(storage.GetProperty("databaseBytes").GetInt64() > 0);
        var projects = storage.GetProperty("projects").EnumerateArray().ToList();
        var keptRow = projects.Single(p => p.GetProperty("id").GetGuid() == kept.Id);
        Assert.Equal(JsonValueKind.Null, keptRow.GetProperty("retention").GetProperty("keepDays").ValueKind);
        Assert.Equal(2, keptRow.GetProperty("scans").GetInt32());
        Assert.Equal(0, keptRow.GetProperty("prunedScans").GetInt32());
        Assert.True(keptRow.GetProperty("databaseBytes").GetInt64() > 0);
        Assert.Equal(4, keptRow.GetProperty("files").GetInt32());
        Assert.Equal(keptScans.Sum(evidence.ScanSize), keptRow.GetProperty("fileBytes").GetInt64());
        var otherRow = projects.Single(p => p.GetProperty("id").GetGuid() == other.Id);
        Assert.Equal(JsonValueKind.Null, otherRow.GetProperty("retention").ValueKind);
        Assert.Equal(1, otherRow.GetProperty("prunedScans").GetInt32());
        Assert.Equal(evidence.ScanSize(otherLatest), otherRow.GetProperty("fileBytes").GetInt64());
        var record = Assert.Single(storage.GetProperty("cleanups").EnumerateArray());
        Assert.Equal("retention", record.GetProperty("kind").GetString());
        Assert.Equal(other.Id, record.GetProperty("projectId").GetGuid());

        // Back to the installation's rule.
        var follow = await admin.PutAsync($"/api/projects/{kept.Id}/retention", new { followInstallation = true });
        Assert.Equal(JsonValueKind.Null, (await follow.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("retention").ValueKind);

        // Wrong limits are refused.
        var wrong = await admin.PutAsync("/api/storage/retention", new { keepScans = 0, keepDays = 40000 });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        var errors = (await wrong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("keepScans", out _));
        Assert.True(errors.TryGetProperty("keepDays", out _));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/projects/{kept.Id}/retention", new { followInstallation = false, keepScans = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync($"/api/projects/{Guid.NewGuid()}/retention", new { followInstallation = true })).StatusCode);
    }

    [Fact]
    public async Task A_scan_of_an_audit_sample_is_not_removed()
    {
        var site = await ProjectAsync();
        var sample = await site.ScanAsync(60, ("/", "logo", "image-alt", "critical"));
        var draftSample = await site.ScanAsync(50, ("/", "logo", "image-alt", "critical"));
        var plain = await site.ScanAsync(40, ("/", "logo", "image-alt", "critical"));
        var latest = await site.ScanAsync(30, ("/", "logo", "image-alt", "critical"));
        await site.AuditAsync(sample, locked: true);
        await site.AuditAsync(draftSample, locked: false);

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/storage/retention", new { keepScans = 1 })).StatusCode);
        var counts = await (await admin.PostAsync("/api/storage/clean-up", null)).Content.ReadFromJsonAsync<Counts>();
        Assert.Equal(1, counts!.Scans);
        Assert.True(evidence.ScanSize(sample) > 0);
        Assert.True(evidence.ScanSize(draftSample) > 0);
        Assert.False(Directory.Exists(ScanDirectory(plain)));
        Assert.True(evidence.ScanSize(latest) > 0);

        // Nobody can delete the scan of a completed audit, alone or with the project's scan data.
        var refused = await admin.DeleteAsync($"/api/scans/{sample}");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

        var deleted = await admin.DeleteAsync($"/api/projects/{site.Id}/scans");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(3, (await deleted.Content.ReadFromJsonAsync<Counts>())!.Scans);
        Assert.True(evidence.ScanSize(sample) > 0);
        Assert.False(Directory.Exists(ScanDirectory(draftSample)));
        Assert.False(Directory.Exists(ScanDirectory(latest)));

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        Assert.Equal([sample], await db.Scans.Where(s => s.ProjectId == site.Id).Select(s => s.Id).ToListAsync());
        Assert.NotEmpty(await db.ScanIssues.Where(o => o.ScanId == sample).ToListAsync());

        // The issue stays, now found last by the audit's scan.
        var issue = await db.Issues.SingleAsync(i => i.ProjectId == site.Id);
        Assert.Equal(sample, issue.LastScanId);
        Assert.Equal(1, await db.CleanupRecords.CountAsync(r => r.Kind == CleanupKind.Project && r.ProjectId == site.Id && r.Scans == 3 && r.UserId != null));

        await AssertNoOrphanedFilesAsync();
    }

    [Fact]
    public async Task Deleting_a_scan_or_all_scan_data_leaves_no_files_behind()
    {
        var site = await ProjectAsync();
        var first = await site.ScanAsync(20, ("/", "logo", "image-alt", "critical"), ("/about", "menu", "button-name", "serious"));
        var second = await site.ScanAsync(10, ("/", "logo", "image-alt", "critical"));
        await site.ReportAsync(first);
        await site.ReportAsync(second);
        var other = await ProjectAsync();
        var otherScan = await other.ScanAsync(10, ("/", "logo", "image-alt", "critical"));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/scans/{first}")).StatusCode);
        Assert.False(Directory.Exists(ScanDirectory(first)));
        await AssertNoOrphanedFilesAsync();

        var deleted = await admin.DeleteAsync($"/api/projects/{site.Id}/scans");
        var counts = await deleted.Content.ReadFromJsonAsync<Counts>();
        Assert.Equal(1, counts!.Scans);
        Assert.Equal(1, counts.Reports);
        Assert.Equal(1, counts.Findings);
        Assert.False(Directory.Exists(ScanDirectory(second)));
        Assert.True(evidence.ScanSize(otherScan) > 0);
        await AssertNoOrphanedFilesAsync();

        // The project and its issues stay.
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync($"/api/projects/{site.Id}")).StatusCode);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        Assert.Equal(2, await db.Issues.CountAsync(i => i.ProjectId == site.Id));
        var kinds = await db.CleanupRecords.Where(r => r.ProjectId == site.Id).OrderBy(r => r.Id).Select(r => r.Kind).ToListAsync();
        Assert.Equal([CleanupKind.Scan, CleanupKind.Project], kinds);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/projects/{Guid.NewGuid()}/scans")).StatusCode);
        Assert.Equal(0, (await (await admin.DeleteAsync($"/api/projects/{site.Id}/scans")).Content.ReadFromJsonAsync<Counts>())!.Scans);
    }

    /// <summary>
    /// Every scan directory belongs to a scan whose results are kept, and every file the database points at is there.
    /// </summary>
    private async Task AssertNoOrphanedFilesAsync()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var kept = (await db.Scans.Where(s => s.PrunedAt == null).Select(s => s.Id).ToListAsync()).ToHashSet();
        foreach (var stored in evidence.StoredScans())
        {
            Assert.Contains(stored, kept);
        }

        var paths = new List<string?>();
        paths.AddRange(await db.ScanPages.Select(p => p.ScreenshotPath).ToListAsync());
        paths.AddRange(await db.ScanIssues.Select(o => o.ScreenshotPath).ToListAsync());
        paths.AddRange(await db.ScanReports.Select(r => r.HtmlPath).ToListAsync());
        var referenced = paths.OfType<string>().Select(path => evidence.Resolve(path)!).ToHashSet();
        foreach (var path in referenced)
        {
            Assert.True(File.Exists(path), path);
        }

        var scansDirectory = Path.Combine(evidence.Root, "scans");
        var onDisk = Directory.Exists(scansDirectory) ? Directory.EnumerateFiles(scansDirectory, "*", SearchOption.AllDirectories).ToList() : [];
        Assert.All(onDisk, file => Assert.Contains(file, referenced));
    }

    private string ScanDirectory(Guid scanId) => Path.Combine(evidence.Root, "scans", scanId.ToString("N"));

    private async Task<JsonElement> TrendAsync(Guid projectId) =>
        (await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{projectId}/trend")).GetProperty("points");

    private async Task<List<long>> IssueIdsAsync(Guid projectId)
    {
        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{projectId}/issues?pageSize=100");
        return [.. list.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).Order()];
    }

    private async Task<TestProject> ProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return new TestProject(app, evidence, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    /// <summary>Stores completed scans of a project with their pages, findings and screenshots, as a worker would.</summary>
    private sealed class TestProject(EqlioApp app, EvidenceStore evidence, Guid projectId)
    {
        private readonly Dictionary<string, long> issues = [];

        public Guid Id => projectId;

        /// <summary>A completed site scan started <paramref name="daysAgo"/> days ago, compared with the one before.</summary>
        public async Task<Guid> ScanAsync(int daysAgo, params (string Path, string Element, string Rule, string Impact)[] findings)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var at = DateTimeOffset.UtcNow.AddDays(-daysAgo);
            var scan = new Scan
            {
                Id = Guid.CreateVersion7(),
                ProjectId = projectId,
                Url = "https://example.com/",
                Mode = ScanMode.Site,
                Status = ScanStatus.Completed,
                CreatedAt = at,
                StartedAt = at,
                FinishedAt = at,
            };
            db.Scans.Add(scan);
            var pages = new Dictionary<string, ScanPage>();
            foreach (var path in findings.Select(f => f.Path).Prepend("/").Distinct())
            {
                pages[path] = new ScanPage { ScanId = scan.Id, Url = "https://example.com" + path, Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
            }

            db.ScanPages.AddRange(pages.Values);
            await db.SaveChangesAsync();
            foreach (var page in pages.Values)
            {
                page.ScreenshotPath = await evidence.WriteAsync(scan.Id, page.Id, "page", Image, CancellationToken.None);
            }

            var index = 0;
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
                        FirstSeenAt = at,
                        LastSeenAt = at,
                    };
                    db.Issues.Add(issue);
                    await db.SaveChangesAsync();
                    issues[finding.Element] = issueId = issue.Id;
                }

                var page = pages[finding.Path];
                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = scan.Id,
                    PageId = page.Id,
                    IssueId = issueId,
                    RuleId = finding.Rule,
                    Impact = finding.Impact,
                    Help = "Help for " + finding.Rule,
                    Viewports = ["desktop"],
                    Selector = finding.Element,
                    Tags = ["wcag2a", "wcag111"],
                    ScreenshotPath = await evidence.WriteAsync(scan.Id, page.Id, (index++).ToString(System.Globalization.CultureInfo.InvariantCulture), Image, CancellationToken.None),
                });
                await db.Issues.Where(i => i.Id == issueId).ExecuteUpdateAsync(set => set
                    .SetProperty(i => i.LastScanId, scan.Id)
                    .SetProperty(i => i.LastSeenAt, at));
            }

            await db.SaveChangesAsync();
            await ScanComparison.StoreAsync(db, scan.Id);
            return scan.Id;
        }

        /// <summary>A finished HTML report of the scan, with its file.</summary>
        public async Task ReportAsync(Guid scanId)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var id = Guid.CreateVersion7();
            var path = await evidence.WriteAsync(EvidenceStore.ReportPathFor(scanId, id, "html"), "<!doctype html>"u8.ToArray(), CancellationToken.None);
            db.ScanReports.Add(new ScanReport { Id = id, ScanId = scanId, Language = "en", Status = ScanReportStatus.Ready, HtmlPath = path, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }

        /// <summary>An audit whose sample was drawn from the scan; completed and locked, or still a draft.</summary>
        public async Task AuditAsync(Guid scanId, bool locked)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            db.Audits.Add(new Audit
            {
                Id = Guid.CreateVersion7(),
                ProjectId = projectId,
                Name = "Audit",
                WcagVersion = "2.2",
                WcagLevel = "AA",
                SampleScanId = scanId,
                Status = locked ? AuditStatus.Completed : AuditStatus.Draft,
                LockedAt = locked ? DateTimeOffset.UtcNow : null,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Counts(int Scans, int Pages, int Findings, int Reports, int Files, long Bytes);

    private sealed record ScanRow(Guid Id, string Status, int IssueCount, int NeedsReviewCount, int PageCount, int PagesDone, JsonElement? Score, DateTimeOffset? PrunedAt)
    {
        public bool Equals(ScanRow? other) =>
            other is not null && Id == other.Id && Status == other.Status && IssueCount == other.IssueCount &&
            NeedsReviewCount == other.NeedsReviewCount && PageCount == other.PageCount && PagesDone == other.PagesDone &&
            Score?.GetRawText() == other.Score?.GetRawText() && PrunedAt == other.PrunedAt;

        public override int GetHashCode() => Id.GetHashCode();
    }
}
