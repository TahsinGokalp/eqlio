using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Eqlio.Tests.Issues;

/// <summary>Filtering, sorting and paging issue lists, and the detail of one issue.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueFilterApiTests(PostgresFixture postgres, ITestOutputHelper output) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;
    private Guid projectId;
    private Guid scanId;
    private readonly Dictionary<string, long> ids = [];

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
        var created = await admin.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com/" });
        projectId = (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        scanId = await QueueScanAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    /// <summary>
    /// Pages: home, blog/a, blog/b, contact. Issues, with their occurrences (page, screen sizes, impact):
    /// <list type="bullet">
    /// <item>alt: image-alt, 1.1.1 (A); home desktop+mobile critical, blog/a desktop critical, blog/b desktop serious</item>
    /// <item>contrast: color-contrast, 1.4.3 (AA); home mobile serious, contact mobile serious</item>
    /// <item>region: best practice; blog/a desktop moderate</item>
    /// <item>review: color-contrast needing review, 1.4.3 (AA); blog/b desktop serious</item>
    /// <item>label: stored before the rule catalog, tags for 4.1.2 (A); contact desktop critical</item>
    /// <item>target: target-size, 2.5.8 (AA); blog/a mobile minor, blog/b mobile minor</item>
    /// </list>
    /// </summary>
    private async Task SeedAsync()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();

        var rules = new Dictionary<string, EngineRule>
        {
            ["image-alt"] = Rule("image-alt", "critical", ["1.1.1"]),
            ["color-contrast"] = Rule("color-contrast", "serious", ["1.4.3"]),
            ["region"] = Rule("region", "moderate", [], bestPractice: true),
            ["target-size"] = Rule("target-size", "serious", ["2.5.8"]),
        };
        db.Add(new RuleCatalog { EngineVersion = "test", CreatedAt = DateTimeOffset.UtcNow, Rules = [.. rules.Values] });

        var pages = new Dictionary<string, ScanPage>();
        foreach (var (name, n) in new[] { ("home", 1), ("blog/a", 2), ("blog/b", 3), ("contact", 4) })
        {
            var url = name == "home" ? "https://example.com/" : $"https://example.com/{name}";
            pages[name] = new ScanPage { ScanId = scanId, Url = url, Sequence = n, Status = ScanPageStatus.Completed, Viewports = ["desktop", "mobile"] };
            db.ScanPages.Add(pages[name]);
        }

        await db.SaveChangesAsync();

        var now = DateTimeOffset.UtcNow;
        var issues = new (string Name, string Rule, ScanIssueKind Kind, (string Page, string[] Viewports, string Impact)[] Occurrences)[]
        {
            ("alt", "image-alt", ScanIssueKind.Violation, [("home", ["desktop", "mobile"], "critical"), ("blog/a", ["desktop"], "critical"), ("blog/b", ["desktop"], "serious")]),
            ("contrast", "color-contrast", ScanIssueKind.Violation, [("home", ["mobile"], "serious"), ("contact", ["mobile"], "serious")]),
            ("region", "region", ScanIssueKind.Violation, [("blog/a", ["desktop"], "moderate")]),
            ("review", "color-contrast", ScanIssueKind.NeedsReview, [("blog/b", ["desktop"], "serious")]),
            ("label", "label", ScanIssueKind.Violation, [("contact", ["desktop"], "critical")]),
            ("target", "target-size", ScanIssueKind.Violation, [("blog/a", ["mobile"], "minor"), ("blog/b", ["mobile"], "minor")]),
        };

        var index = 0;
        foreach (var (name, ruleId, kind, occurrences) in issues)
        {
            var fingerprint = IssueFingerprint.Compute(ruleId, name, null);
            var issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                Kind = kind,
                RuleId = ruleId,
                // Each issue first and last found a day apart, in the order listed.
                FirstSeenAt = now.AddDays(index - 10),
                LastSeenAt = now.AddDays(-index),
                LastScanId = scanId,
            };
            index++;
            db.Issues.Add(issue);
            await db.SaveChangesAsync();
            ids[name] = issue.Id;

            foreach (var (page, viewports, impact) in occurrences)
            {
                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = scanId,
                    PageId = pages[page].Id,
                    IssueId = issue.Id,
                    Kind = kind,
                    RuleId = ruleId,
                    EngineRuleId = rules.GetValueOrDefault(ruleId)?.Id,
                    Impact = impact,
                    Help = $"Help for {ruleId}",
                    Description = $"Description of {ruleId}",
                    HelpUrl = $"https://example.org/rules/{ruleId}",
                    // Findings stored before the rule catalog carry the engine's tags.
                    Tags = rules.ContainsKey(ruleId) ? [] : ["wcag2a", "wcag412"],
                    Viewports = viewports,
                    Selector = $"#{name}",
                    Html = $"<div id=\"{name}\"></div>",
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static EngineRule Rule(string id, string impact, string[] criteria, bool bestPractice = false) => new()
    {
        EngineVersion = "test",
        RuleId = id,
        Impact = impact,
        Help = $"Help for {id}",
        Criteria = criteria,
        BestPractice = bestPractice,
        EnabledByDefault = true,
    };

    [Theory]
    // No filter: failures only (no kind given), most affected pages first, then most severe.
    [InlineData("", "alt,contrast,target,label,region")]
    [InlineData("impact=critical", "alt,label")]
    [InlineData("impact=critical&impact=minor", "alt,target,label")]
    [InlineData("impact=critical,minor", "alt,target,label")]
    [InlineData("criterion=1.4.3", "contrast")]
    [InlineData("criterion=1.4.3&kind=violation,needsReview", "contrast,review")]
    [InlineData("criterion=4.1.2", "label")]
    [InlineData("criterion=1.1.1,2.5.8", "alt,target")]
    // Levels are cumulative: AA is A and AA, AAA all three; best practices (region) check no criterion.
    [InlineData("level=A", "alt,label")]
    [InlineData("level=AA", "alt,contrast,target,label")]
    [InlineData("level=AAA", "alt,contrast,target,label")]
    [InlineData("level=A,AA", "alt,contrast,target,label")]
    [InlineData("level=AA&kind=needsReview", "review")]
    [InlineData("level=A&kind=needsReview", "")]
    [InlineData("url=blog", "alt,target,region")]
    [InlineData("url=CONTACT", "label,contrast")]
    [InlineData("viewport=mobile", "contrast,target,alt")]
    [InlineData("viewport=desktop", "alt,label,region")]
    [InlineData("kind=needsReview", "review")]
    [InlineData("kind=violation", "alt,contrast,target,label,region")]
    [InlineData("kind=violation,needsReview", "alt,contrast,target,label,review,region")]
    [InlineData("shared=true", "alt,contrast,target")]
    [InlineData("shared=false", "label,region")]
    [InlineData("element=%23CONT", "contrast")]
    [InlineData("element=id%3D%22la", "label")]
    [InlineData("element=nothing", "")]
    // Together: every filter must match.
    [InlineData("level=AA&viewport=mobile", "contrast,target,alt")]
    [InlineData("url=blog&viewport=mobile&impact=minor", "target")]
    [InlineData("kind=violation&criterion=1.4.3", "contrast")]
    [InlineData("impact=serious&url=contact", "contrast")]
    [InlineData("url=/contact&viewport=desktop&level=A", "label")]
    // Severity is the most severe occurrence left by the other filters: on blog/b the image is only serious.
    [InlineData("impact=serious&url=blog/b", "alt")]
    [InlineData("impact=serious&url=blog/b&kind=violation,needsReview", "review,alt")]
    [InlineData("impact=critical&url=blog/b", "")]
    [InlineData("impact=critical&level=A&url=blog&viewport=desktop&kind=violation&criterion=1.1.1", "alt")]
    // Shared is counted on every page of the list, whatever the page filter: the contrast issue on the contact page
    // is shared, the label issue there is not.
    [InlineData("shared=true&url=contact", "contrast")]
    [InlineData("shared=false&url=contact", "label")]
    [InlineData("shared=true&viewport=desktop", "alt")]
    [InlineData("shared=true&element=target&impact=minor", "target")]
    public async Task Each_filter_alone_and_together_lists_the_matching_issues(string filter, string expected)
    {
        await SeedAsync();

        var scanList = await ListAsync($"/api/scans/{scanId}/issue-groups?{filter}");
        Assert.Equal(expected, Names(scanList));
        Assert.Equal(scanList.Items.Count, scanList.Total);

        // The project's list holds the same issues, as this is the latest scan.
        var projectList = await ListAsync($"/api/projects/{projectId}/issues?{filter}");
        Assert.Equal(expected, Names(projectList));
    }

    [Fact]
    public async Task Filters_on_pages_and_screen_sizes_count_only_the_matching_occurrences()
    {
        await SeedAsync();

        var blog = await ListAsync($"/api/scans/{scanId}/issue-groups?url=blog");
        var alt = Assert.Single(blog.Items, i => i.Id == ids["alt"]);
        Assert.Equal(2, alt.PageCount);
        Assert.Equal(["https://example.com/blog/a", "https://example.com/blog/b"], alt.SamplePages.Select(p => p.Url));
        Assert.Equal("critical", alt.Impact);

        var mobile = await ListAsync($"/api/scans/{scanId}/issue-groups?viewport=mobile");
        alt = Assert.Single(mobile.Items, i => i.Id == ids["alt"]);
        Assert.Equal(1, alt.PageCount);
        Assert.Equal(1, alt.OccurrenceCount);
    }

    [Theory]
    [InlineData("sort=rule", "contrast,review,alt,label,region,target")]
    [InlineData("sort=rule&dir=desc", "target,region,label,alt,contrast,review")]
    [InlineData("sort=impact", "alt,label,contrast,review,region,target")]
    [InlineData("sort=impact&dir=asc", "target,region,contrast,review,alt,label")]
    [InlineData("sort=occurrences", "alt,contrast,target,label,review,region")]
    [InlineData("sort=pages&dir=asc", "label,review,region,contrast,target,alt")]
    [InlineData("sort=firstSeen", "target,label,review,region,contrast,alt")]
    [InlineData("sort=lastSeen", "alt,contrast,region,review,label,target")]
    public async Task Lists_sort_by_the_chosen_column(string sort, string expected)
    {
        await SeedAsync();
        Assert.Equal(expected, Names(await ListAsync($"/api/scans/{scanId}/issue-groups?{sort}&kind=violation,needsReview")));
    }

    [Fact]
    public async Task Lists_come_in_pages_with_the_total_and_the_criteria_found()
    {
        await SeedAsync();

        var first = await ListAsync($"/api/scans/{scanId}/issue-groups?pageSize=4&kind=violation,needsReview");
        Assert.Equal("alt,contrast,target,label", Names(first));
        Assert.Equal(6, first.Total);
        Assert.Equal(1, first.Page);
        Assert.Equal(4, first.PageSize);

        var second = await ListAsync($"/api/scans/{scanId}/issue-groups?pageSize=4&page=2&kind=violation,needsReview");
        Assert.Equal("review,region", Names(second));
        Assert.Equal(6, second.Total);

        var beyond = await ListAsync($"/api/scans/{scanId}/issue-groups?pageSize=4&page=3&kind=violation,needsReview");
        Assert.Empty(beyond.Items);
        Assert.Equal(6, beyond.Total);

        // The criteria of the whole scope, whatever the filters, in WCAG order and the language asked for.
        var filtered = await ListAsync($"/api/scans/{scanId}/issue-groups?kind=needsReview&lang=de");
        Assert.Equal(["1.1.1", "1.4.3", "2.5.8", "4.1.2"], filtered.Criteria.Select(c => c.Number));
        Assert.Equal("Nicht-Text-Inhalt", filtered.Criteria[0].Name);
    }

    [Theory]
    [InlineData("impact=urgent", "impact")]
    [InlineData("criterion=9.9.9", "criterion")]
    [InlineData("level=AAAA", "level")]
    [InlineData("viewport=tablet", "viewport")]
    [InlineData("kind=open", "kind")]
    [InlineData("shared=yes", "shared")]
    [InlineData("sort=severity", "sort")]
    [InlineData("sort=1", "sort")]
    [InlineData("dir=up", "dir")]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=201", "pageSize")]
    [InlineData("pageSize=x", "pageSize")]
    public async Task Unknown_filter_values_are_refused(string filter, string field)
    {
        var response = await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups?{filter}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Problem>();
        Assert.Contains(field, problem!.Errors.Keys);
    }

    [Fact]
    public async Task An_issue_shows_its_rule_criteria_and_elements_page_by_page()
    {
        await SeedAsync();

        var detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids["alt"]}?lang=tr");
        Assert.Equal(projectId, detail!.ProjectId);
        Assert.Equal("Example", detail.ProjectName);
        Assert.Equal(scanId, detail.ScanId);
        Assert.Equal("image-alt", detail.RuleId);
        Assert.Equal("violation", detail.Kind);
        Assert.Equal("critical", detail.Impact);
        Assert.Equal("Description of image-alt", detail.Description);
        Assert.Equal("https://example.org/rules/image-alt", detail.HelpUrl);
        Assert.Equal("1.1.1", Assert.Single(detail.Criteria).Number);
        Assert.Equal("Metin Dışı İçerik", detail.Criteria[0].Name);
        Assert.Equal(["desktop", "mobile"], detail.Viewports);
        Assert.Equal(3, detail.PageCount);
        Assert.Equal(3, detail.OccurrenceCount);
        Assert.Equal(scanId, Assert.Single(detail.Scans).Id);
        Assert.Equal(3, detail.Pages.Total);
        Assert.Equal(3, detail.Pages.Items.Count);
        var home = Assert.Single(detail.Pages.Items, p => p.Url == "https://example.com/");
        var element = Assert.Single(home.Elements);
        Assert.Equal("#alt", element.Selector);
        Assert.Equal("<div id=\"alt\"></div>", element.Html);
        Assert.Equal(["desktop", "mobile"], element.Viewports);
        Assert.False(element.HasScreenshot);

        var paged = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids["alt"]}?pageSize=2&page=2");
        Assert.Single(paged!.Pages.Items);
        Assert.Equal(3, paged.Pages.Total);

        // Stored before the rule catalog: the criteria come from the tags.
        var label = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids["label"]}");
        Assert.Equal("4.1.2", Assert.Single(label!.Criteria).Number);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync("/api/issues/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/issues/{ids["alt"]}?scan={Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/issues/{ids["alt"]}?pageSize=0")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/issues/{ids["alt"]}")).StatusCode);
    }

    /// <summary>A project with 1,000 issues on 200 pages, about 10,000 occurrences; prints the response times.</summary>
    [Fact]
    public async Task A_project_with_a_thousand_issues_is_listed_in_pages_quickly()
    {
        const int issueCount = 1000;
        const int pageCount = 200;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var rules = new[]
            {
                Rule("image-alt", "critical", ["1.1.1"]),
                Rule("color-contrast", "serious", ["1.4.3"]),
                Rule("link-name", "serious", ["2.4.4", "4.1.2"]),
                Rule("region", "moderate", [], bestPractice: true),
                Rule("target-size", "serious", ["2.5.8"]),
            };
            db.Add(new RuleCatalog { EngineVersion = "test", CreatedAt = DateTimeOffset.UtcNow, Rules = [.. rules] });
            var pages = Enumerable.Range(1, pageCount)
                .Select(n => new ScanPage { ScanId = scanId, Url = $"https://example.com/p/{n}", Sequence = n, Status = ScanPageStatus.Completed, Viewports = ["desktop", "mobile"] })
                .ToList();
            db.ScanPages.AddRange(pages);
            await db.SaveChangesAsync();

            var impacts = new[] { "critical", "serious", "moderate", "minor" };
            var random = new Random(11);
            var issues = new List<Issue>();
            for (var n = 0; n < issueCount; n++)
            {
                var rule = rules[n % rules.Length];
                var kind = n % 7 == 0 ? ScanIssueKind.NeedsReview : ScanIssueKind.Violation;
                var fingerprint = IssueFingerprint.Compute(rule.RuleId, $"element-{n}", null);
                var issue = new Issue
                {
                    ProjectId = projectId,
                    Fingerprint = fingerprint.Fingerprint,
                    Signature = fingerprint.Signature,
                    Kind = kind,
                    RuleId = rule.RuleId,
                    FirstSeenAt = DateTimeOffset.UtcNow,
                    LastSeenAt = DateTimeOffset.UtcNow,
                    LastScanId = scanId,
                };

                // Most issues are on a few pages; every 50th, a shared element, on every page.
                var on = n % 50 == 0 ? pageCount : random.Next(1, 20);
                foreach (var page in pages.OrderBy(_ => random.Next()).Take(on))
                {
                    issue.Occurrences.Add(new ScanIssue
                    {
                        ScanId = scanId,
                        PageId = page.Id,
                        Kind = kind,
                        RuleId = rule.RuleId,
                        EngineRuleId = rule.Id,
                        Impact = impacts[random.Next(impacts.Length)],
                        Help = rule.Help,
                        HelpUrl = "https://example.org/rule",
                        Viewports = random.Next(3) switch { 0 => ["desktop"], 1 => ["mobile"], _ => ["desktop", "mobile"] },
                        Selector = $"#element-{n}",
                        Html = $"<div id=\"element-{n}\">{new string('x', 200)}</div>",
                    });
                }

                issues.Add(issue);
            }

            db.Issues.AddRange(issues);
            await db.SaveChangesAsync();
            // PostgreSQL's background analysis would update the statistics shortly after a scan this size; do it now.
            await db.Database.ExecuteSqlRawAsync("ANALYZE");
            output.WriteLine($"Stored {issueCount} issues with {await db.ScanIssues.CountAsync()} occurrences on {pageCount} pages.");
        }

        // The first request warms up the application and the database.
        await ListAsync($"/api/projects/{projectId}/issues");

        foreach (var query in new[]
                 {
                     "",
                     "page=20",
                     "sort=rule&page=10",
                     "impact=critical&level=AA",
                     "url=/p/1&viewport=mobile",
                     "kind=violation&criterion=1.4.3&sort=occurrences",
                 })
        {
            var times = new List<double>();
            IssueList list = null!;
            for (var run = 0; run < 5; run++)
            {
                var watch = Stopwatch.StartNew();
                list = await ListAsync($"/api/projects/{projectId}/issues?{query}");
                times.Add(watch.Elapsed.TotalMilliseconds);
            }

            times.Sort();
            output.WriteLine($"/api/projects/{{id}}/issues?{query}: {list.Total} issues, {list.Items.Count} listed, median {times[2]:F0} ms, slowest {times[^1]:F0} ms");
            Assert.True(list.Items.Count <= 50);
            Assert.True(times[2] < 2000, $"The median response took {times[2]:F0} ms.");
        }

        var all = await ListAsync($"/api/projects/{projectId}/issues?kind=violation,needsReview");
        Assert.Equal(issueCount, all.Total);
        Assert.Equal(50, all.Items.Count);
        Assert.Equal(pageCount, all.Items[0].PageCount);

        foreach (var format in new[] { "csv", "json" })
        {
            var exportWatch = Stopwatch.StartNew();
            var bytes = await admin.Http.GetByteArrayAsync($"/api/projects/{projectId}/issues/export?format={format}");
            output.WriteLine($"/api/projects/{{id}}/issues/export?format={format}: {bytes.Length / 1024} KiB, {exportWatch.Elapsed.TotalMilliseconds:F0} ms");
            Assert.True(exportWatch.Elapsed.TotalSeconds < 30, $"The {format} export took {exportWatch.Elapsed.TotalSeconds:F0} s.");
        }

        var detailWatch = Stopwatch.StartNew();
        var detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{all.Items[0].Id}");
        output.WriteLine($"/api/issues/{{id}} on {detail!.PageCount} pages: {detailWatch.Elapsed.TotalMilliseconds:F0} ms");
        Assert.Equal(50, detail.Pages.Items.Count);
    }

    private async Task<Guid> QueueScanAsync()
    {
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        Assert.Equal(HttpStatusCode.Created, queued.StatusCode);
        return (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    private async Task<IssueList> ListAsync(string path)
    {
        // The expected orders here are by pages; the default order, by priority, has its own tests (IssuePriorityApiTests).
        if (!path.Contains("sort=", StringComparison.Ordinal))
        {
            path += (path.Contains('?') ? "&" : "?") + "sort=pages";
        }

        var response = await admin.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IssueList>())!;
    }

    private string Names(IssueList list)
    {
        var names = ids.ToDictionary(pair => pair.Value, pair => pair.Key);
        return string.Join(',', list.Items.Select(item => names[item.Id]));
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Criterion(string Number, string Name);

    private sealed record SamplePage(long Id, string Url);

    private sealed record Group(long Id, string Impact, int OccurrenceCount, int PageCount, List<SamplePage> SamplePages);

    private sealed record IssueList(List<Group> Items, int Total, int Page, int PageSize, List<Criterion> Criteria);

    private sealed record Element(long Id, string? Selector, string? Html, List<string> Viewports, bool HasScreenshot);

    private sealed record DetailPage(long Id, string Url, List<Element> Elements);

    private sealed record DetailPages(List<DetailPage> Items, int Total);

    private sealed record ScanRef(Guid Id);

    private sealed record Detail(
        Guid ProjectId,
        string ProjectName,
        Guid ScanId,
        string Kind,
        string RuleId,
        string Impact,
        string? Description,
        string? HelpUrl,
        List<Criterion> Criteria,
        List<string> Viewports,
        int OccurrenceCount,
        int PageCount,
        List<ScanRef> Scans,
        DetailPages Pages);

    private sealed record Problem(Dictionary<string, string[]> Errors);
}
