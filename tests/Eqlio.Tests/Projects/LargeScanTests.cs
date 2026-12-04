using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Eqlio.Tests.Projects;

/// <summary>Reading the results of a scan of 5000 pages, one page of them at a time.</summary>
[Collection(PostgresCollection.Name)]
public sealed class LargeScanTests(PostgresFixture postgres, ITestOutputHelper output) : IAsyncLifetime
{
    private const int PageCount = 5000;

    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task A_scan_of_5000_pages_is_read_one_page_at_a_time()
    {
        var scanId = await SeedAsync();

        var detail = (await admin.Http.GetFromJsonAsync<ScanDetail>($"/api/scans/{scanId}"))!;
        Assert.Equal(PageCount - 10, detail.CheckedPageCount);
        Assert.Equal(PageCount, detail.Summary.PageCount);
        Assert.Equal((PageCount - 10) * 4, detail.Summary.IssueCount);

        // Pages in visiting order, 50 at a time by default.
        var first = (await admin.Http.GetFromJsonAsync<Paged<Page>>($"/api/scans/{scanId}/pages"))!;
        Assert.Equal(PageCount, first.Total);
        Assert.Equal(50, first.PageSize);
        Assert.Equal([.. Enumerable.Range(1, 50).Select(n => $"https://example.com/page/{n}")], first.Items.Select(p => p.Url));
        Assert.All(first.Items, p => Assert.Equal(4, p.IssueCount));
        var last = (await admin.Http.GetFromJsonAsync<Paged<Page>>($"/api/scans/{scanId}/pages?page=25&pageSize=200&viewport=desktop"))!;
        Assert.Equal(200, last.Items.Count);
        Assert.Equal("https://example.com/page/5000", last.Items[^1].Url);
        Assert.Equal("failed", last.Items[^1].Status);
        Assert.Equal(0, last.Items[^1].IssueCount);
        Assert.Equal(2, last.Items[0].IssueCount);
        Assert.Empty((await admin.Http.GetFromJsonAsync<Paged<Page>>($"/api/scans/{scanId}/pages?page=26&pageSize=200"))!.Items);

        // One page by its id, as in the list, so a shared link with a page filter can name the page.
        var single = (await admin.Http.GetFromJsonAsync<Page>($"/api/scans/{scanId}/pages/{first.Items[0].Id}?viewport=desktop"))!;
        Assert.Equal(first.Items[0] with { IssueCount = 2 }, single);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/pages/{first.Items[0].Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}/pages/{long.MaxValue}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/pages/{first.Items[0].Id}?viewport=tv")).StatusCode);

        // Findings counted by rule, most severe first; the screen size counts leave the screen size filter out.
        var groups = (await admin.Http.GetFromJsonAsync<RuleGroups>($"/api/scans/{scanId}/rule-groups?kind=violation"))!;
        Assert.Equal(["image-alt", "link-name", "target-size", "region"], groups.Items.Select(g => g.RuleId));
        Assert.Equal((PageCount - 10) * 4, groups.Total);
        Assert.All(groups.Items, g => Assert.Equal(PageCount - 10, g.PageCount));
        Assert.Equal(["desktop", "mobile"], groups.Items[0].Viewports);
        Assert.Equal(new ViewportCount("desktop", (PageCount - 10) * 2), groups.Viewports[0]);
        Assert.Equal(new ViewportCount("mobile", (PageCount - 10) * 3), groups.Viewports[1]);
        Assert.Equal("1.1.1", Assert.Single(groups.Items[0].Criteria).Number);
        Assert.True(groups.Items.Single(g => g.RuleId == "region").BestPractice);

        var onePage = first.Items[0].Id;
        var atDesktop = (await admin.Http.GetFromJsonAsync<RuleGroups>($"/api/scans/{scanId}/rule-groups?kind=violation&viewport=desktop&pageId={onePage}"))!;
        Assert.Equal(["image-alt", "link-name"], atDesktop.Items.Select(g => g.RuleId));
        Assert.All(atDesktop.Items, g => Assert.Equal(["desktop"], g.Viewports));
        Assert.Equal(2, atDesktop.Total);
        Assert.Equal(4, atDesktop.AnyViewportTotal);
        Assert.Equal([new ViewportCount("desktop", 2), new ViewportCount("mobile", 3)], atDesktop.Viewports);

        // The elements of one rule, in pages.
        var elements = (await admin.Http.GetFromJsonAsync<Paged<Finding>>($"/api/scans/{scanId}/findings?rule=region&kind=violation&page=2&pageSize=10"))!;
        Assert.Equal(PageCount - 10, elements.Total);
        Assert.Equal(10, elements.Items.Count);
        Assert.All(elements.Items, f => Assert.Equal("region", f.RuleId));
        Assert.Equal("https://example.com/page/11", elements.Items[0].PageUrl);
        var onPage = (await admin.Http.GetFromJsonAsync<Paged<Finding>>($"/api/scans/{scanId}/findings?pageId={onePage}&viewport=mobile&lang=de"))!;
        Assert.Equal(["image-alt", "region", "target-size", "color-contrast"], onPage.Items.Select(f => f.RuleId));
        Assert.Equal("Nicht-Text-Inhalt", onPage.Items[0].Criteria[0].Name);

        foreach (var query in new[] { "pages?page=0", "pages?pageSize=201", "pages?viewport=tv", "findings?kind=other", "findings?pageSize=0", "rule-groups?viewport=tv", "rule-groups?kind=x" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/{query}")).StatusCode);
        }

        foreach (var path in new[] { "pages", "findings", "rule-groups" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/{path}")).StatusCode);
        }
    }

    /// <summary>
    /// Times the requests the scan page makes. The numbers are written to the test output; the limit only catches a
    /// request that reads the whole scan again.
    /// </summary>
    [Fact]
    public async Task A_scan_of_5000_pages_is_read_in_time()
    {
        var scanId = await SeedAsync();
        var pageId = (await admin.Http.GetFromJsonAsync<Paged<Page>>($"/api/scans/{scanId}/pages?page=50"))!.Items[0].Id;

        foreach (var path in new[]
        {
            $"/api/scans/{scanId}",
            $"/api/scans/{scanId}/pages",
            $"/api/scans/{scanId}/pages?page=100&viewport=mobile",
            $"/api/scans/{scanId}/rule-groups?kind=violation&lang=tr",
            $"/api/scans/{scanId}/rule-groups?kind=violation&viewport=mobile&pageId={pageId}",
            $"/api/scans/{scanId}/findings?rule=image-alt&kind=violation",
            $"/api/scans/{scanId}/findings?rule=region&kind=violation&page=99",
        })
        {
            var (median, bytes) = await TimeAsync(path);
            output.WriteLine($"{path.Replace(scanId.ToString(), "{id}")}: {median} ms, {bytes} bytes");
            Assert.True(median < 2000, $"{path} took {median} ms");
            Assert.True(bytes < 100_000, $"{path} answered {bytes} bytes");
        }
    }

    /// <summary>The median time of five requests after a first one, and the size of the answer.</summary>
    private async Task<(long Median, long Bytes)> TimeAsync(string path)
    {
        var first = await admin.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var bytes = (await first.Content.ReadAsByteArrayAsync()).LongLength;

        var times = new List<long>();
        for (var i = 0; i < 5; i++)
        {
            var watch = Stopwatch.StartNew();
            var response = await admin.Http.GetAsync(path);
            await response.Content.ReadAsByteArrayAsync();
            times.Add(watch.ElapsedMilliseconds);
        }

        times.Sort();
        return (times[2], bytes);
    }

    /// <summary>
    /// A finished site scan of 5000 pages checked at two screen sizes: every page has four failing elements and one
    /// result to review, ten pages failed to load.
    /// </summary>
    private async Task<Guid> SeedAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = "Large", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/", mode = "site" });
        Assert.Equal(HttpStatusCode.Created, queued.StatusCode);
        var scanId = (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        await db.Database.ExecuteSqlAsync($"""
            UPDATE "Scans" SET "Status" = 'Completed', "FinishedAt" = now() WHERE "Id" = {scanId};

            INSERT INTO "ScanPages" ("ScanId", "Url", "Depth", "Sequence", "Status", "Reason", "Title", "Viewports")
            SELECT {scanId}, 'https://example.com/page/' || n, 1, n,
                   CASE WHEN n % 500 = 0 THEN 'Failed' ELSE 'Completed' END,
                   CASE WHEN n % 500 = 0 THEN 'LoadFailed' END,
                   'Page ' || n,
                   CASE WHEN n % 500 = 0 THEN ARRAY[]::text[] ELSE ARRAY['desktop', 'mobile'] END
            FROM generate_series(1, {PageCount}) AS n;

            INSERT INTO "ScanIssues" ("ScanId", "PageId", "Kind", "RuleId", "Impact", "Help", "Description", "HelpUrl", "Tags", "Viewports", "Selector", "Html")
            SELECT p."ScanId", p."Id", r.kind, r.rule, r.impact, r.help, 'Ensures the element follows the rule ' || r.rule,
                   'https://dequeuniversity.com/rules/axe/4.10/' || r.rule, r.tags, r.viewports,
                   'main > section:nth-child(' || p."Sequence" % 7 || ') > ' || r.rule,
                   '<div class="card card-' || p."Sequence" || '"><a href="/page/' || p."Sequence" || '">Read more about this page</a></div>'
            FROM "ScanPages" p
            CROSS JOIN (VALUES
                ('Violation', 'image-alt', 'critical', 'Images must have alternative text', ARRAY['wcag2a', 'wcag111'], ARRAY['desktop', 'mobile']),
                ('Violation', 'link-name', 'serious', 'Links must have discernible text', ARRAY['wcag2a', 'wcag244'], ARRAY['desktop']),
                ('Violation', 'region', 'moderate', 'All page content should be contained by landmarks', ARRAY['best-practice'], ARRAY['mobile']),
                ('Violation', 'target-size', 'serious', 'All touch targets must be 24px large', ARRAY['wcag22aa', 'wcag258'], ARRAY['mobile']),
                ('NeedsReview', 'color-contrast', 'serious', 'Elements must meet minimum color contrast ratio thresholds', ARRAY['wcag2aa', 'wcag143'], ARRAY['desktop', 'mobile'])
            ) AS r(kind, rule, impact, help, tags, viewports)
            WHERE p."ScanId" = {scanId} AND p."Status" = 'Completed'
            ORDER BY p."Sequence";

            ANALYZE "ScanPages";
            ANALYZE "ScanIssues";
            """);

        return scanId;
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Summary(int PageCount, int IssueCount);

    private sealed record ScanDetail(Summary Summary, int CheckedPageCount);

    private sealed record Paged<T>(List<T> Items, int Total, int Page, int PageSize);

    private sealed record Page(long Id, string Url, string Status, int IssueCount);

    private sealed record Criterion(string Number, string Name);

    private sealed record Finding(long Id, string RuleId, string? PageUrl, List<Criterion> Criteria);

    private sealed record RuleGroup(string RuleId, bool BestPractice, List<Criterion> Criteria, List<string> Viewports, int ElementCount, int PageCount);

    private sealed record ViewportCount(string Viewport, int Count);

    private sealed record RuleGroups(List<RuleGroup> Items, int Total, int AnyViewportTotal, List<ViewportCount> Viewports);
}
