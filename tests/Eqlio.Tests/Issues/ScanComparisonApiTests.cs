using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Issues;

/// <summary>What changed between scans, through the API, on stored scans.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ScanComparisonApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_scan_shows_its_changes_and_the_issue_list_filters_the_new_ones()
    {
        var site = await ProjectAsync();
        var first = await site.ScanAsync(("/", ["desktop"]), ("/about", ["desktop"]));
        site.Find(first, "/", "logo", "image-alt");
        site.Find(first, "/", "photo", "image-alt");
        site.Find(first, "/about", "menu", "button-name");
        site.Find(first, "/about", "badge", "image-alt");
        await site.SaveAsync();
        await site.CompareAsync(first);

        // The second scan loses the about page, fixes the photo and finds a new link and a new banner.
        var second = await site.ScanAsync(("/", ["desktop"]), ("/about", null));
        site.Find(second, "/", "logo", "image-alt");
        site.Find(second, "/", "link", "link-name");
        site.Find(second, "/", "banner", "image-alt", impact: "minor");
        await site.SaveAsync();
        await site.CompareAsync(second);

        var detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/scans/{second}");
        var comparison = detail!.Comparison!;
        Assert.Equal((first, second, 1, true), (comparison.EarlierScanId, comparison.LaterScanId, comparison.CommonPageCount, comparison.Stored));
        Assert.Equal((2, 0, 1, 1), (comparison.New.Count, comparison.Reopened.Count, comparison.Fixed.Count, comparison.Recurring.Count));
        Assert.Equal(new[] { site.Issue("banner"), site.Issue("link") }.Order(), comparison.New.Items.Select(i => i.Id).Order());

        // A fixed issue is shown as the earlier scan found it.
        var fixedIssue = Assert.Single(comparison.Fixed.Items);
        Assert.Equal((site.Issue("photo"), first), (fixedIssue.Id, fixedIssue.ScanId));

        // The issues of the page the second scan could not check are in no group.
        Assert.DoesNotContain(site.Issue("menu"), AllIds(comparison));
        Assert.DoesNotContain(site.Issue("badge"), AllIds(comparison));

        // The list asks for a number per group; the most severe come first.
        var limited = await admin.Http.GetFromJsonAsync<Comparison>($"/api/scans/{second}/comparison?limit=1");
        Assert.Equal(2, limited!.New.Count);
        Assert.Equal([site.Issue("link")], limited.New.Items.Select(i => i.Id));

        // The issue list of the scan, only what is new in it.
        var list = await admin.Http.GetFromJsonAsync<GroupList>($"/api/scans/{second}/issue-groups?change=new");
        Assert.Equal(new[] { site.Issue("banner"), site.Issue("link") }.Order(), list!.Items.Select(i => i.Id).Order());
        list = await admin.Http.GetFromJsonAsync<GroupList>($"/api/scans/{second}/issue-groups?change=recurring");
        Assert.Equal([site.Issue("logo")], list!.Items.Select(i => i.Id));
        list = await admin.Http.GetFromJsonAsync<GroupList>($"/api/scans/{first}/issue-groups?change=new");
        Assert.Empty(list!.Items);

        // The first scan had nothing to compare with.
        detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/scans/{first}");
        Assert.Null(detail!.Comparison!.EarlierScanId);
        Assert.Equal(0, detail.Comparison.New.Count);
    }

    [Fact]
    public async Task An_issue_found_at_a_screen_size_the_other_scan_did_not_check_is_neither_fixed_nor_new()
    {
        var site = await ProjectAsync();
        var first = await site.ScanAsync(("/", ["desktop", "mobile"]));
        site.Find(first, "/", "menu", "button-name", viewports: ["mobile"]);
        site.Find(first, "/", "photo", "image-alt", viewports: ["desktop", "mobile"]);
        await site.SaveAsync();

        // Checked on wide screens only, where the narrow screen's menu is not shown.
        var second = await site.ScanAsync(("/", ["desktop"]));
        site.Find(second, "/", "photo", "image-alt", viewports: ["desktop"]);
        await site.SaveAsync();
        var changes = await site.CompareAsync(second);
        Assert.Equal(ScanChangeKind.Recurring, Assert.Single(changes).Value);

        // Narrow screens again: the scan before did not check narrow screens, so the menu is in no group.
        var third = await site.ScanAsync(("/", ["desktop", "mobile"]));
        site.Find(third, "/", "menu", "button-name", viewports: ["mobile"]);
        await site.SaveAsync();
        changes = await site.CompareAsync(third);
        Assert.Equal(ScanChangeKind.Fixed, changes[site.Issue("photo")]);
        Assert.False(changes.ContainsKey(site.Issue("menu")));

        // Compared directly with the first scan, the menu is found again and the photo fixed.
        var direct = await admin.Http.GetFromJsonAsync<Comparison>($"/api/scans/{third}/comparison?with={first}");
        Assert.False(direct!.Stored);
        Assert.Equal([site.Issue("menu")], direct.Recurring.Items.Select(i => i.Id));
        Assert.Equal([site.Issue("photo")], direct.Fixed.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task An_issue_that_comes_back_is_reopened_and_a_scan_without_a_stored_comparison_is_compared_on_request()
    {
        var site = await ProjectAsync();
        var first = await site.ScanAsync(("/", ["desktop"]));
        site.Find(first, "/", "photo", "image-alt");
        await site.SaveAsync();
        var second = await site.ScanAsync(("/", ["desktop"]));
        await site.SaveAsync();
        var third = await site.ScanAsync(("/", ["desktop"]));
        site.Find(third, "/", "photo", "image-alt");
        await site.SaveAsync();

        // Stored before comparisons existed: computed now, against the completed scan before.
        var comparison = (await admin.Http.GetFromJsonAsync<Detail>($"/api/scans/{third}"))!.Comparison!;
        Assert.False(comparison.Stored);
        Assert.Equal(second, comparison.EarlierScanId);
        Assert.Equal([site.Issue("photo")], comparison.Reopened.Items.Select(i => i.Id));
        Assert.Equal(0, comparison.New.Count);

        // A scan that has not completed has no comparison of its own.
        var running = await site.ScanAsync(("/", ["desktop"]));
        await site.SaveAsync(running, ScanStatus.Running);
        Assert.Null((await admin.Http.GetFromJsonAsync<Detail>($"/api/scans/{running}"))!.Comparison);
    }

    [Fact]
    public async Task Wrong_comparison_requests_are_refused()
    {
        var site = await ProjectAsync();
        var first = await site.ScanAsync(("/", ["desktop"]));
        await site.SaveAsync();
        var elsewhere = await (await ProjectAsync()).ScanAsync(("/", ["desktop"]));

        await AssertProblemAsync(await admin.Http.GetAsync($"/api/scans/{first}/comparison?with={first}"), "with");
        await AssertProblemAsync(await admin.Http.GetAsync($"/api/scans/{first}/comparison?with={elsewhere}"), "with");
        await AssertProblemAsync(await admin.Http.GetAsync($"/api/scans/{first}/comparison?limit=5000"), "limit");
        await AssertProblemAsync(await admin.Http.GetAsync($"/api/scans/{first}/issue-groups?change=fixed"), "change");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{first}/comparison?with={Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/comparison")).StatusCode);
    }

    private static IEnumerable<long> AllIds(Comparison comparison) =>
        new[] { comparison.New, comparison.Reopened, comparison.Fixed, comparison.Recurring }.SelectMany(group => group.Items).Select(i => i.Id);

    private static async Task AssertProblemAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _), $"No error for {field}");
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
        private readonly List<(Guid Scan, string Path, string Element, string Rule, string Impact, string[] Viewports)> findings = [];
        private readonly Dictionary<(Guid, string), long> pages = [];
        private DateTimeOffset clock = DateTimeOffset.UtcNow.AddHours(-1);

        public long Issue(string element) => issues[element];

        /// <summary>A completed scan with pages at these paths, checked at these screen sizes; null for a page that failed.</summary>
        public async Task<Guid> ScanAsync(params (string Path, string[]? Viewports)[] checkedPages)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            clock = clock.AddMinutes(1);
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
            var added = checkedPages.Select(page => (page.Path, Entity: new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://example.com" + page.Path,
                Status = page.Viewports is null ? ScanPageStatus.Failed : ScanPageStatus.Completed,
                Viewports = page.Viewports ?? [],
            })).ToList();
            db.ScanPages.AddRange(added.Select(page => page.Entity));
            await db.SaveChangesAsync();
            foreach (var (path, entity) in added)
            {
                pages[(scan.Id, path)] = entity.Id;
            }

            return scan.Id;
        }

        public void Find(Guid scan, string path, string element, string rule, string impact = "critical", string[]? viewports = null) =>
            findings.Add((scan, path, element, rule, impact, viewports ?? ["desktop"]));

        /// <summary>Stores the findings so far, each linked to its element's issue.</summary>
        public async Task SaveAsync(Guid? scanId = null, ScanStatus? status = null)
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
                    Viewports = finding.Viewports,
                    Selector = finding.Element,
                });
            }

            findings.Clear();
            await db.SaveChangesAsync();
            if (scanId is { } id && status is { } newStatus)
            {
                await db.Scans.Where(s => s.Id == id).ExecuteUpdateAsync(set => set.SetProperty(s => s.Status, newStatus));
            }
        }

        /// <summary>Stores the scan's comparison with the one before, as a worker does when the scan completes.</summary>
        public async Task<IReadOnlyDictionary<long, ScanChangeKind>> CompareAsync(Guid scanId)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var result = await ScanComparison.StoreAsync(db, scanId);
            return result?.Changes ?? new Dictionary<long, ScanChangeKind>();
        }
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Item(long Id, Guid ScanId, string Impact);

    private sealed record ChangeGroup(int Count, List<Item> Items);

    private sealed record Comparison(
        Guid? EarlierScanId, Guid? LaterScanId, int CommonPageCount, bool Stored,
        ChangeGroup New, ChangeGroup Reopened, ChangeGroup Fixed, ChangeGroup Recurring);

    private sealed record Detail(Comparison? Comparison);

    private sealed record GroupList(List<Item> Items, int Total);
}
