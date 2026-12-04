using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

[Collection(PostgresCollection.Name)]
public sealed class ProjectApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task Create_with_defaults_then_show_and_list()
    {
        var response = await admin.PostAsync("/api/projects", new { name = "  Example  ", baseUrl = "https://Example.com" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = (await response.Content.ReadFromJsonAsync<Project>())!;
        Assert.Equal($"/api/projects/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal("Example", created.Name);
        Assert.Equal("https://example.com/", created.BaseUrl);
        Assert.Equal("en", created.DefaultLanguage);
        Assert.Equal(100, created.Settings.MaxPages);
        Assert.True(created.Settings.UseSitemap);
        Assert.True(created.Settings.FollowLinks);
        Assert.Equal(10, created.Settings.MaxDepth);
        Assert.True(created.Settings.RespectRobotsTxt);
        Assert.Equal(500, created.Settings.RequestDelayMs);
        Assert.Equal(["desktop", "mobile"], created.Settings.Viewports);
        Assert.Equal("2.2", created.Settings.WcagVersion);
        Assert.Equal("AA", created.Settings.WcagLevel);
        Assert.Equal(2, created.Settings.Concurrency);
        Assert.Empty(created.Settings.IncludePatterns);
        Assert.Empty(created.Settings.ExcludePatterns);

        var shown = await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{created.Id}");
        Assert.Equal(created.Id, shown!.Id);
        Assert.Equal(0, shown.ScanCount);

        var list = await admin.Http.GetFromJsonAsync<List<ProjectListItem>>("/api/projects");
        var item = Assert.Single(list!);
        Assert.Equal("Example", item.Name);
        Assert.Null(item.LastScan);
    }

    [Fact]
    public async Task Create_and_update_with_every_setting()
    {
        var id = await CreateAsync("Docs", "https://docs.example.com/start");

        var update = await admin.PutAsync($"/api/projects/{id}", new
        {
            name = "Documentation",
            baseUrl = "https://docs.example.com/",
            defaultLanguage = "de",
            settings = new
            {
                maxPages = 500,
                useSitemap = false,
                followLinks = true,
                maxDepth = 3,
                respectRobotsTxt = false,
                requestDelayMs = 2000,
                includePatterns = new[] { "/guide/*", "", "/guide/*", " /api/* " },
                excludePatterns = new[] { "/archive/*" },
                viewports = new[] { "desktop", "Mobile" },
                wcagVersion = "2.1",
                wcagLevel = "a",
                concurrency = 4,
            },
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var shown = (await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{id}"))!;
        Assert.Equal("Documentation", shown.Name);
        Assert.Equal("https://docs.example.com/", shown.BaseUrl);
        Assert.Equal("de", shown.DefaultLanguage);
        Assert.Equal(500, shown.Settings.MaxPages);
        Assert.False(shown.Settings.UseSitemap);
        Assert.True(shown.Settings.FollowLinks);
        Assert.Equal(3, shown.Settings.MaxDepth);
        Assert.False(shown.Settings.RespectRobotsTxt);
        Assert.Equal(2000, shown.Settings.RequestDelayMs);
        Assert.Equal(["/guide/*", "/api/*"], shown.Settings.IncludePatterns);
        Assert.Equal(["/archive/*"], shown.Settings.ExcludePatterns);
        Assert.Equal(["desktop", "mobile"], shown.Settings.Viewports);
        Assert.Equal("2.1", shown.Settings.WcagVersion);
        Assert.Equal("A", shown.Settings.WcagLevel);
        Assert.Equal(4, shown.Settings.Concurrency);
        Assert.True(shown.UpdatedAt >= shown.CreatedAt);
    }

    [Fact]
    public async Task Invalid_fields_are_reported_one_by_one()
    {
        var response = await admin.PostAsync("/api/projects", new
        {
            name = " ",
            baseUrl = "ftp://example.com",
            defaultLanguage = "xx",
            settings = new
            {
                maxPages = 0,
                maxDepth = 0,
                requestDelayMs = -1,
                includePatterns = new[] { "blog/*" },
                excludePatterns = new[] { "/a b" },
                viewports = new[] { "tv" },
                wcagVersion = "3.0",
                wcagLevel = "AAA",
                concurrency = 11,
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors;
        Assert.Equal(
            [
                "baseUrl", "defaultLanguage", "name", "settings.concurrency", "settings.excludePatterns",
                "settings.includePatterns", "settings.maxDepth", "settings.maxPages", "settings.requestDelayMs",
                "settings.viewports", "settings.wcagLevel", "settings.wcagVersion",
            ],
            errors.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(await admin.Http.GetFromJsonAsync<List<ProjectListItem>>("/api/projects") ?? []);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("example.com")]
    [InlineData("https://user:secret@example.com")]
    [InlineData("javascript:alert(1)")]
    public async Task Invalid_home_addresses_are_refused(string baseUrl)
    {
        var response = await admin.PostAsync("/api/projects", new { name = "Example", baseUrl });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["baseUrl"], (await response.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);
    }

    [Fact]
    public async Task Limits_on_names_pages_patterns_and_viewports()
    {
        var response = await admin.PostAsync("/api/projects", new
        {
            name = new string('x', 101),
            baseUrl = "https://example.com",
            settings = new
            {
                maxPages = 10_001,
                maxDepth = 101,
                requestDelayMs = 60_001,
                includePatterns = Enumerable.Range(0, 51).Select(i => $"/p{i}").ToArray(),
                excludePatterns = new[] { "/" + new string('x', 500) },
                viewports = Array.Empty<string>(),
                concurrency = 0,
            },
        });

        var errors = (await response.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors;
        Assert.Equal(
            [
                "name", "settings.concurrency", "settings.excludePatterns", "settings.includePatterns", "settings.maxDepth",
                "settings.maxPages", "settings.requestDelayMs", "settings.viewports",
            ],
            errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Update_validates_and_leaves_the_project_unchanged_on_errors()
    {
        var id = await CreateAsync("Example", "https://example.com");

        var response = await admin.PutAsync($"/api/projects/{id}", new { name = "", baseUrl = "https://example.org" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var shown = (await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{id}"))!;
        Assert.Equal("Example", shown.Name);
        Assert.Equal("https://example.com/", shown.BaseUrl);
    }

    [Fact]
    public async Task Project_names_are_unique_whatever_the_case()
    {
        var first = await CreateAsync("Example Shop", "https://example.com");
        var second = await CreateAsync("Docs", "https://docs.example.com");

        var taken = await admin.PostAsync("/api/projects", new { name = "  example SHOP ", baseUrl = "https://example.org" });
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal("projectNameTaken", (await taken.Content.ReadFromJsonAsync<ErrorCode>())!.Code);

        // Renaming onto another project's name is refused too, keeping one's own name (in another case) is not.
        var renamed = await admin.PutAsync($"/api/projects/{second}", new { name = "EXAMPLE shop", baseUrl = "https://docs.example.com" });
        Assert.Equal(HttpStatusCode.Conflict, renamed.StatusCode);
        Assert.Equal("Docs", (await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{second}"))!.Name);
        var kept = await admin.PutAsync($"/api/projects/{first}", new { name = "example shop", baseUrl = "https://example.com" });
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);

        Assert.Equal(2, (await admin.Http.GetFromJsonAsync<List<ProjectListItem>>("/api/projects"))!.Count);
    }

    private sealed record ErrorCode(string Code);

    [Fact]
    public async Task Projects_created_at_the_same_time_with_one_name_make_one_project()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(n =>
            admin.PostAsync("/api/projects", new { name = n % 2 == 0 ? "Same Name" : "same NAME", baseUrl = $"https://example.com/{n}" })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        foreach (var conflict in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
        {
            Assert.Equal("projectNameTaken", (await conflict.Content.ReadFromJsonAsync<ErrorCode>())!.Code);
        }
        Assert.Single((await admin.Http.GetFromJsonAsync<List<ProjectListItem>>("/api/projects"))!);

        // The database refuses a second name in another case even without the API's check.
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        db.Projects.Add(new Core.Projects.Project
        {
            Id = Guid.CreateVersion7(),
            Name = "SAME name",
            BaseUrl = "https://example.org/",
            DefaultLanguage = "en",
            Settings = new(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        var refused = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(Core.Projects.Project.NameIndex, Assert.IsType<Npgsql.PostgresException>(refused.InnerException).ConstraintName);
    }

    [Fact]
    public async Task Unknown_projects_answer_404()
    {
        var path = $"/api/projects/{Guid.NewGuid()}";

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync(path, new { name = "x", baseUrl = "https://example.com" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"{path}/scans")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"{path}/scans", null)).StatusCode);
    }

    [Fact]
    public async Task Scans_start_only_under_a_project()
    {
        // The old top-level endpoint no longer starts scans.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/scans", new { url = "https://example.com" })).StatusCode);

        var id = await CreateAsync("Example", "https://example.com/home");

        var home = await admin.PostAsync($"/api/projects/{id}/scans", null);
        Assert.Equal(HttpStatusCode.Created, home.StatusCode);
        var homeScan = (await home.Content.ReadFromJsonAsync<Scan>())!;
        Assert.Equal("https://example.com/home", homeScan.Url);
        Assert.Equal(id, homeScan.ProjectId);
        Assert.Equal("Example", homeScan.ProjectName);
        Assert.Equal("pending", homeScan.Status);
        Assert.Equal("site", homeScan.Mode);

        var page = await admin.PostAsync($"/api/projects/{id}/scans", new { url = "https://EXAMPLE.com/contact" });
        Assert.Equal(HttpStatusCode.Created, page.StatusCode);
        var pageScan = (await page.Content.ReadFromJsonAsync<Scan>())!;
        Assert.Equal("https://example.com/contact", pageScan.Url);
        Assert.Equal("page", pageScan.Mode);

        var badMode = await admin.PostAsync($"/api/projects/{id}/scans", new { mode = "everything" });
        Assert.Equal(["mode"], (await badMode.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var otherSite = await admin.PostAsync($"/api/projects/{id}/scans", new { url = "https://example.org/" });
        Assert.Equal(HttpStatusCode.BadRequest, otherSite.StatusCode);
        Assert.Equal(["url"], (await otherSite.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var invalid = await admin.PostAsync($"/api/projects/{id}/scans", new { url = "nope" });
        Assert.Equal(["url"], (await invalid.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var projectScans = await admin.Http.GetFromJsonAsync<List<Scan>>($"/api/projects/{id}/scans");
        Assert.Equal(["https://example.com/contact", "https://example.com/home"], projectScans!.Select(scan => scan.Url));

        var allScans = await admin.Http.GetFromJsonAsync<List<Scan>>("/api/scans");
        Assert.All(allScans!, scan => Assert.Equal("Example", scan.ProjectName));

        var detail = await admin.Http.GetFromJsonAsync<ScanDetail>($"/api/scans/{homeScan.Id}");
        Assert.Equal(id, detail!.Summary.ProjectId);

        var list = await admin.Http.GetFromJsonAsync<List<ProjectListItem>>("/api/projects");
        var item = Assert.Single(list!);
        Assert.Equal(2, item.ScanCount);
        Assert.Equal("https://example.com/contact", item.LastScan!.Url);
    }

    [Fact]
    public async Task A_site_scan_from_another_page_keeps_a_copy_of_the_settings()
    {
        var id = await CreateAsync("Example", "https://example.com/");
        var response = await admin.PostAsync($"/api/projects/{id}/scans", new { url = "https://example.com/docs/", mode = "site" });
        var scan = (await response.Content.ReadFromJsonAsync<Scan>())!;
        Assert.Equal("site", scan.Mode);
        Assert.Equal("https://example.com/docs/", scan.Url);

        // Later changes to the project do not change a queued scan.
        await admin.PutAsync($"/api/projects/{id}", new { name = "Example", baseUrl = "https://example.com/", settings = new { maxPages = 7 } });
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        Assert.Equal(100, (await db.Scans.SingleAsync()).Settings.MaxPages);
    }

    [Fact]
    public async Task Scans_are_cancelled_and_show_their_pages()
    {
        var id = await CreateAsync("Example", "https://example.com/");
        var waiting = (await (await admin.PostAsync($"/api/projects/{id}/scans", null)).Content.ReadFromJsonAsync<Scan>())!;
        var running = (await (await admin.PostAsync($"/api/projects/{id}/scans", null)).Content.ReadFromJsonAsync<Scan>())!;

        long pageId;
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.Scans.Where(s => s.Id == running.Id).ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, Core.Scans.ScanStatus.Running)
                .SetProperty(s => s.HeartbeatAt, DateTimeOffset.UtcNow));
            var done = new Core.Scans.ScanPage
            {
                ScanId = running.Id,
                Url = "https://example.com/",
                Status = Core.Scans.ScanPageStatus.Completed,
                HttpStatus = 200,
                Title = "Home",
                Viewports = ["desktop", "mobile"],
            };
            db.ScanPages.AddRange(
                done,
                new Core.Scans.ScanPage { ScanId = running.Id, Url = "https://example.com/a", Sequence = 1, Depth = 1 },
                new Core.Scans.ScanPage
                {
                    ScanId = running.Id,
                    Url = "https://example.com/private",
                    Sequence = 2,
                    Status = Core.Scans.ScanPageStatus.Skipped,
                    Reason = Core.Scans.ScanPageReason.Robots,
                });
            await db.SaveChangesAsync();
            pageId = done.Id;
            var rule = new Core.Rules.EngineRule
            {
                EngineVersion = "1.0.0",
                RuleId = "image-alt",
                Impact = "critical",
                Help = "Images need text",
                Criteria = ["1.1.1"],
            };
            db.RuleCatalogs.Add(new Core.Rules.RuleCatalog { EngineVersion = "1.0.0", Rules = [rule] });
            await db.SaveChangesAsync();
            db.ScanIssues.AddRange(
                new Core.Scans.ScanIssue { ScanId = running.Id, PageId = pageId, RuleId = "image-alt", EngineRuleId = rule.Id, Impact = "critical", Help = "Images need text", Viewports = ["mobile"] },
                new Core.Scans.ScanIssue
                {
                    ScanId = running.Id,
                    PageId = pageId,
                    Kind = Core.Scans.ScanIssueKind.NeedsReview,
                    RuleId = "color-contrast",
                    Impact = "serious",
                    Help = "Contrast",
                    Tags = ["wcag2aa", "wcag143"],
                });
            await db.SaveChangesAsync();
        }

        var detail = (await admin.Http.GetFromJsonAsync<ScanDetail>($"/api/scans/{running.Id}"))!;
        Assert.Equal(2, detail.Summary.PageCount);
        Assert.Equal(1, detail.Summary.PagesDone);
        Assert.Equal(1, detail.CheckedPageCount);
        Assert.Equal(1, detail.Summary.IssueCount);
        Assert.Equal(1, detail.Summary.NeedsReviewCount);
        Assert.Equal(["desktop", "mobile"], detail.Viewports);

        var pages = (await admin.Http.GetFromJsonAsync<PageList>($"/api/scans/{running.Id}/pages"))!;
        Assert.Equal(3, pages.Total);
        Assert.Equal(["completed", "queued", "skipped"], pages.Items.Select(p => p.Status));
        Assert.Equal("robots", pages.Items[2].Reason);
        Assert.Equal(1, pages.Items[0].IssueCount);
        Assert.Equal(["desktop", "mobile"], pages.Items[0].Viewports);
        Assert.Empty(pages.Items[1].Viewports);
        var desktopPages = (await admin.Http.GetFromJsonAsync<PageList>($"/api/scans/{running.Id}/pages?viewport=desktop"))!;
        Assert.Equal(0, desktopPages.Items[0].IssueCount);

        var findings = (await admin.Http.GetFromJsonAsync<FindingList>($"/api/scans/{running.Id}/findings"))!;
        Assert.Equal(2, findings.Total);
        Assert.All(findings.Items, issue => Assert.Equal(pageId, issue.PageId));
        Assert.All(findings.Items, issue => Assert.Equal("https://example.com/", issue.PageUrl));
        Assert.Equal(["mobile"], findings.Items[0].Viewports);

        // Criteria come from the rule catalog, or from the tags of issues stored before it.
        var violation = findings.Items[0];
        Assert.Equal("violation", violation.Kind);
        var nonText = Assert.Single(violation.Criteria);
        Assert.Equal(new Criterion("1.1.1", "Non-text Content", "A", "2.0"), nonText);
        var review = findings.Items[1];
        Assert.Equal("needsReview", review.Kind);
        Assert.Equal("1.4.3", Assert.Single(review.Criteria).Number);

        var turkish = (await admin.Http.GetFromJsonAsync<FindingList>($"/api/scans/{running.Id}/findings?lang=tr"))!;
        Assert.Equal("Metin Dışı İçerik", turkish.Items[0].Criteria[0].Name);

        // A waiting scan is closed at once.
        var cancelWaiting = await admin.PostAsync($"/api/scans/{waiting.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Accepted, cancelWaiting.StatusCode);
        Assert.Equal("cancelled", (await cancelWaiting.Content.ReadFromJsonAsync<Scan>())!.Status);

        // A running one is asked to stop; its worker closes it.
        var cancelRunning = await admin.PostAsync($"/api/scans/{running.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Accepted, cancelRunning.StatusCode);
        var flagged = (await cancelRunning.Content.ReadFromJsonAsync<Scan>())!;
        Assert.Equal("running", flagged.Status);
        Assert.True(flagged.CancelRequested);

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/scans/{waiting.Id}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/scans/{Guid.NewGuid()}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{running.Id}/cancel", null, withToken: false)).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_project_deletes_its_scans_and_issues()
    {
        var keep = await CreateAsync("Keep", "https://keep.example.com");
        var remove = await CreateAsync("Remove", "https://remove.example.com");
        await admin.PostAsync($"/api/projects/{keep}/scans", null);
        var removedScan = (await (await admin.PostAsync($"/api/projects/{remove}/scans", null)).Content.ReadFromJsonAsync<Scan>())!;

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            db.ScanIssues.Add(new Core.Scans.ScanIssue { ScanId = removedScan.Id, RuleId = "image-alt", Impact = "critical", Help = "Images need text" });
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync($"/api/projects/{remove}", withToken: false)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{remove}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{remove}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{removedScan.Id}")).StatusCode);

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            Assert.Equal(0, await db.ScanIssues.CountAsync());
            Assert.Equal(keep, (await db.Scans.SingleAsync()).ProjectId);
        }
    }

    private async Task<Guid> CreateAsync(string name, string baseUrl)
    {
        var response = await admin.PostAsync("/api/projects", new { name, baseUrl });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Project>())!.Id;
    }

    private sealed record ValidationProblem(Dictionary<string, string[]> Errors);

    private sealed record Settings(
        int MaxPages,
        bool UseSitemap,
        bool FollowLinks,
        int MaxDepth,
        bool RespectRobotsTxt,
        int RequestDelayMs,
        List<string> IncludePatterns,
        List<string> ExcludePatterns,
        List<string> Viewports,
        string WcagVersion,
        string WcagLevel,
        int Concurrency);

    private sealed record Project(
        Guid Id,
        string Name,
        string BaseUrl,
        string DefaultLanguage,
        Settings Settings,
        int ScanCount,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt);

    private sealed record Scan(
        Guid Id,
        Guid ProjectId,
        string ProjectName,
        string Url,
        string Mode,
        string Status,
        int IssueCount,
        int NeedsReviewCount,
        int PageCount,
        int PagesDone,
        bool CancelRequested);

    private sealed record Page(long Id, string Url, string Status, string? Reason, int IssueCount, List<string> Viewports);

    private sealed record Criterion(string Number, string Name, string Level, string Version);

    private sealed record Issue(long? PageId, string? PageUrl, string Kind, string RuleId, List<Criterion> Criteria, List<string> Viewports);

    private sealed record ScanDetail(Scan Summary, List<string> Viewports, int CheckedPageCount);

    private sealed record PageList(List<Page> Items, int Total, int Page, int PageSize);

    private sealed record FindingList(List<Issue> Items, int Total, int Page, int PageSize);

    private sealed record ProjectListItem(Guid Id, string Name, string BaseUrl, int ScanCount, Scan? LastScan);
}
