using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Issues;

/// <summary>Issues with their affected pages through the API.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_scan_lists_its_issues_with_the_number_of_affected_pages_and_some_of_them()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await QueueScanAsync(projectId);
        var (header, photo) = await StoreAsync(projectId, scanId, pages: 7);

        var list = await admin.Http.GetFromJsonAsync<GroupList>($"/api/scans/{scanId}/issue-groups?lang=de");
        var groups = list!.Items;

        Assert.Equal(2, list.Total);
        Assert.Equal(2, groups.Count);
        var first = groups[0];
        Assert.Equal(header, first.Id);
        Assert.Equal(7, first.PageCount);
        Assert.Equal(8, first.OccurrenceCount); // twice on the first page
        Assert.Equal(5, first.SamplePages.Count);
        Assert.Equal("critical", first.Impact);
        Assert.Equal(["desktop", "mobile"], first.Viewports);
        Assert.Equal(scanId, first.ScanId);
        Assert.Equal("1.1.1", Assert.Single(first.Criteria).Number);
        Assert.Equal(photo, groups[1].Id);
        Assert.Equal(1, groups[1].PageCount);
        Assert.Equal("https://example.com/p/1", Assert.Single(groups[1].SamplePages).Url);

        // Each finding of the scan names its issue.
        var findings = await admin.Http.GetFromJsonAsync<FindingList>($"/api/scans/{scanId}/findings");
        Assert.Equal(9, findings!.Items.Count(i => i.IssueId == header || i.IssueId == photo));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/issue-groups")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/scans/{scanId}/issue-groups")).StatusCode);
    }

    [Fact]
    public async Task A_project_lists_its_issues_from_the_latest_scan_that_found_them()
    {
        var projectId = await CreateProjectAsync();
        var older = await QueueScanAsync(projectId);
        var (header, photo) = await StoreAsync(projectId, older, pages: 3);
        var newer = await QueueScanAsync(projectId);
        await StoreAsync(projectId, newer, pages: 6, photo: false);

        var issues = (await admin.Http.GetFromJsonAsync<GroupList>($"/api/projects/{projectId}/issues"))!.Items;
        Assert.Equal(2, issues.Count);
        var headerIssue = Assert.Single(issues, i => i.Id == header);
        Assert.Equal(newer, headerIssue.ScanId);
        Assert.Equal(6, headerIssue.PageCount);
        var photoIssue = Assert.Single(issues, i => i.Id == photo);
        Assert.Equal(older, photoIssue.ScanId);

        // Deleting the newer scan points the header issue back at the older one.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/scans/{newer}")).StatusCode);
        issues = (await admin.Http.GetFromJsonAsync<GroupList>($"/api/projects/{projectId}/issues"))!.Items;
        headerIssue = Assert.Single(issues, i => i.Id == header);
        Assert.Equal(older, headerIssue.ScanId);
        Assert.Equal(3, headerIssue.PageCount);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/issues")).StatusCode);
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
    /// Stores <paramref name="pages"/> pages, each with the header's logo (twice on the first page, and in the
    /// mobile viewport on the second), and a photo on the first page, linked to their issues as a scan does.
    /// </summary>
    private async Task<(long Header, long Photo)> StoreAsync(Guid projectId, Guid scanId, int pages, bool photo = true)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var header = await IssueAsync(db, projectId, scanId, "header");
        // Only the issues a scan finds are touched by it.
        var photoIssue = photo ? await IssueAsync(db, projectId, scanId, "photo") : null;

        for (var n = 1; n <= pages; n++)
        {
            var page = new ScanPage { ScanId = scanId, Url = $"https://example.com/p/{n}", Sequence = n, Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
            db.ScanPages.Add(page);
            await db.SaveChangesAsync();
            db.ScanIssues.Add(Finding(scanId, page.Id, header.Id, n == 2 ? "mobile" : "desktop", n == 3 ? "serious" : "critical"));
            if (n == 1)
            {
                db.ScanIssues.Add(Finding(scanId, page.Id, header.Id, "desktop", "serious"));
                if (photoIssue is not null)
                {
                    db.ScanIssues.Add(Finding(scanId, page.Id, photoIssue.Id, "desktop", "critical"));
                }
            }
        }

        await db.SaveChangesAsync();
        return (header.Id, photoIssue?.Id ?? 0);
    }

    private static async Task<Issue> IssueAsync(EqlioDbContext db, Guid projectId, Guid scanId, string element)
    {
        var fingerprint = IssueFingerprint.Compute(ScanIssueKind.Violation, "image-alt", element, null);
        var issue = await db.Issues.FirstOrDefaultAsync(i => i.ProjectId == projectId && i.Fingerprint == fingerprint.Fingerprint);
        if (issue is null)
        {
            issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                RuleId = "image-alt",
                FirstSeenAt = DateTimeOffset.UtcNow,
            };
            db.Issues.Add(issue);
        }

        issue.LastSeenAt = DateTimeOffset.UtcNow;
        issue.LastScanId = scanId;
        await db.SaveChangesAsync();
        return issue;
    }

    private static ScanIssue Finding(Guid scanId, long pageId, long issueId, string viewport, string impact) => new()
    {
        ScanId = scanId,
        PageId = pageId,
        IssueId = issueId,
        RuleId = "image-alt",
        Impact = impact,
        Help = "Images must have alternative text",
        Tags = ["wcag2a", "wcag111"],
        Viewports = [viewport],
        Selector = "img",
    };

    private sealed record IdOnly(Guid Id);

    private sealed record Criterion(string Number);

    private sealed record SamplePage(long Id, string Url);

    private sealed record Group(
        long Id, Guid ScanId, string Impact, List<string> Viewports, List<Criterion> Criteria, int OccurrenceCount, int PageCount, List<SamplePage> SamplePages);

    private sealed record GroupList(List<Group> Items, int Total);

    private sealed record FindingDto(long Id, long? IssueId);

    private sealed record FindingList(List<FindingDto> Items);
}
