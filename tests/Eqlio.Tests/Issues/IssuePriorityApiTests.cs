using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Issues;

/// <summary>Issue lists in priority order, and the priority with its reasons in an issue's detail.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssuePriorityApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_critical_issue_in_a_shared_header_is_listed_before_the_same_issue_on_one_page()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await QueueScanAsync(projectId);
        // The single-page issue has more elements, so ordering by occurrences would put it first.
        var (header, photo, contrast) = await StoreAsync(projectId, scanId, pages: 4);

        foreach (var path in new[] { $"/api/scans/{scanId}/issue-groups", $"/api/projects/{projectId}/issues" })
        {
            var list = (await admin.Http.GetFromJsonAsync<GroupList>(path))!.Items;
            Assert.Equal([header, photo, contrast], list.Select(i => i.Id));
            var first = list[0].Priority!;
            Assert.Equal(IssuePriority.Version, first.Version);
            Assert.True(first.Shared);
            Assert.Equal(4, first.Pages);
            Assert.Equal(4, first.CheckedPages);
            Assert.Equal("A", first.Level);
            Assert.Equal(["blind", "deaf", "cognitive"], first.Groups);
            Assert.True(list[0].Priority!.Value > list[1].Priority!.Value);

            var ascending = (await admin.Http.GetFromJsonAsync<GroupList>($"{path}?sort=priority&dir=asc"))!.Items;
            Assert.Equal([contrast, photo, header], ascending.Select(i => i.Id));

            // Other orders still carry each issue's priority.
            var byOccurrences = (await admin.Http.GetFromJsonAsync<GroupList>($"{path}?sort=occurrences"))!.Items;
            Assert.Equal(photo, byOccurrences[0].Id);
            Assert.All(byOccurrences, i => Assert.NotNull(i.Priority));
        }

        // Paging walks the same order.
        var page2 = (await admin.Http.GetFromJsonAsync<GroupList>($"/api/scans/{scanId}/issue-groups?pageSize=1&page=2"))!;
        Assert.Equal(3, page2.Total);
        Assert.Equal(photo, Assert.Single(page2.Items).Id);

        // The export follows the priority order too.
        var json = await admin.Http.GetFromJsonAsync<ExportList>($"/api/scans/{scanId}/issue-groups/export?format=json");
        Assert.Equal([header, photo, contrast], json!.Issues.Select(i => i.Id));
    }

    [Fact]
    public async Task An_important_page_raises_the_priority_and_the_detail_explains_it()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await QueueScanAsync(projectId);
        var (header, photo, contrast) = await StoreAsync(projectId, scanId, pages: 4);

        var detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{photo}");
        Assert.False(detail!.Priority!.Important);
        Assert.False(detail.Priority.Shared);
        Assert.Equal(1, detail.Priority.Pages);
        Assert.Equal("critical", detail.Priority.Impact);
        var before = detail.Priority.Value;

        var saved = await admin.PutAsync($"/api/projects/{projectId}", new
        {
            name = $"Example {Guid.NewGuid():N}",
            baseUrl = "https://example.com/",
            settings = new { importantPatterns = new[] { "/p/1", " ", "/p/1" } },
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var project = await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{projectId}");
        Assert.Equal(["/p/1"], project!.Settings.ImportantPatterns);

        detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{photo}");
        Assert.True(detail!.Priority!.Important);
        Assert.True(detail.Priority.Value > before);

        var list = (await admin.Http.GetFromJsonAsync<GroupList>($"/api/projects/{projectId}/issues"))!.Items;
        Assert.True(Assert.Single(list, i => i.Id == photo).Priority!.Important);
        Assert.False(Assert.Single(list, i => i.Id == contrast).Priority!.Important);
        Assert.True(Assert.Single(list, i => i.Id == header).Priority!.Important);

        var invalid = await admin.PutAsync($"/api/projects/{projectId}", new
        {
            name = "Example",
            baseUrl = "https://example.com/",
            settings = new { importantPatterns = new[] { "checkout" } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("settings.importantPatterns", await invalid.Content.ReadAsStringAsync());
    }

    private async Task<Guid> CreateProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    private async Task<Guid> QueueScanAsync(Guid projectId)
    {
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        Assert.Equal(HttpStatusCode.Created, queued.StatusCode);
        return (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    /// <summary>
    /// Stores <paramref name="pages"/> pages with a critical image in the shared header on each, a critical image on
    /// the first page only (five times) and a serious contrast failure on the second page.
    /// </summary>
    private async Task<(long Header, long Photo, long Contrast)> StoreAsync(Guid projectId, Guid scanId, int pages)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var header = await IssueAsync(db, projectId, scanId, "image-alt", "header");
        var photo = await IssueAsync(db, projectId, scanId, "image-alt", "photo");
        var contrast = await IssueAsync(db, projectId, scanId, "color-contrast", "text");

        for (var n = 1; n <= pages; n++)
        {
            var page = new ScanPage { ScanId = scanId, Url = $"https://example.com/p/{n}", Sequence = n, Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
            db.ScanPages.Add(page);
            await db.SaveChangesAsync();
            db.ScanIssues.Add(Finding(scanId, page.Id, header.Id, "image-alt", "critical", ["wcag2a", "wcag111"]));
            if (n == 1)
            {
                for (var i = 0; i < 5; i++)
                {
                    db.ScanIssues.Add(Finding(scanId, page.Id, photo.Id, "image-alt", "critical", ["wcag2a", "wcag111"]));
                }
            }

            if (n == 2)
            {
                db.ScanIssues.Add(Finding(scanId, page.Id, contrast.Id, "color-contrast", "serious", ["wcag2aa", "wcag143"]));
            }
        }

        await db.SaveChangesAsync();
        return (header.Id, photo.Id, contrast.Id);
    }

    private static async Task<Issue> IssueAsync(EqlioDbContext db, Guid projectId, Guid scanId, string rule, string element)
    {
        var fingerprint = IssueFingerprint.Compute(rule, element, null);
        var issue = new Issue
        {
            ProjectId = projectId,
            Fingerprint = fingerprint.Fingerprint,
            Signature = fingerprint.Signature,
            RuleId = rule,
            FirstSeenAt = DateTimeOffset.UtcNow,
            LastSeenAt = DateTimeOffset.UtcNow,
            LastScanId = scanId,
        };
        db.Issues.Add(issue);
        await db.SaveChangesAsync();
        return issue;
    }

    private static ScanIssue Finding(Guid scanId, long pageId, long issueId, string rule, string impact, string[] tags) => new()
    {
        ScanId = scanId,
        PageId = pageId,
        IssueId = issueId,
        RuleId = rule,
        Impact = impact,
        Help = rule,
        Tags = tags,
        Viewports = ["desktop"],
        Selector = "img",
    };

    private sealed record IdOnly(Guid Id);

    private sealed record Priority(
        int Value, int Version, string Impact, int Pages, int CheckedPages, bool Shared, string? Level, List<string> Groups, bool Important);

    private sealed record Group(long Id, Priority? Priority);

    private sealed record GroupList(List<Group> Items, int Total);

    private sealed record Detail(long Id, Priority? Priority);

    private sealed record ExportItem(long Id);

    private sealed record ExportList(List<ExportItem> Issues);

    private sealed record Settings(List<string> ImportantPatterns);

    private sealed record Project(Settings Settings);
}
