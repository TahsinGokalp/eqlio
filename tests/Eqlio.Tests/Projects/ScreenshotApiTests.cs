using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

/// <summary>Serving and deleting screenshots through the API.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ScreenshotApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task Screenshots_are_served_to_signed_in_users_only()
    {
        var (_, scanId, pageId, issueId) = await CreateScanWithScreenshotsAsync();

        var findings = await admin.Http.GetFromJsonAsync<Paged<Issue>>($"/api/scans/{scanId}/findings");
        var issue = Assert.Single(findings!.Items, i => i.Id == issueId);
        Assert.True(issue.HasScreenshot);
        Assert.Null(issue.ScreenshotSkip);
        var hidden = Assert.Single(findings.Items, i => i.Id != issueId);
        Assert.False(hidden.HasScreenshot);
        Assert.Equal("hidden", hidden.ScreenshotSkip);
        var pages = await admin.Http.GetFromJsonAsync<Paged<Page>>($"/api/scans/{scanId}/pages");
        Assert.True(Assert.Single(pages!.Items).HasScreenshot);

        var response = await admin.Http.GetAsync($"/api/scans/{scanId}/issues/{issueId}/screenshot");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/webp", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Image, await response.Content.ReadAsByteArrayAsync());
        Assert.Contains("private", response.Headers.CacheControl?.ToString());

        var page = await admin.Http.GetAsync($"/api/scans/{scanId}/pages/{pageId}/screenshot");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        // Without a session: 401, for both kinds.
        var anonymous = app.NewClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync($"/api/scans/{scanId}/issues/{issueId}/screenshot")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync($"/api/scans/{scanId}/pages/{pageId}/screenshot")).StatusCode);

        // An issue without a screenshot, an issue of another scan, and an unknown one: 404.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}/issues/{hidden.Id}/screenshot")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/issues/{issueId}/screenshot")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}/issues/999999/screenshot")).StatusCode);
    }

    [Fact]
    public async Task A_path_outside_the_storage_directory_is_never_served()
    {
        var (_, scanId, _, issueId) = await CreateScanWithScreenshotsAsync();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.ScanIssues.Where(i => i.Id == issueId)
                .ExecuteUpdateAsync(set => set.SetProperty(i => i.ScreenshotPath, "../../etc/passwd"));
        }

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}/issues/{issueId}/screenshot")).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_scan_deletes_its_files()
    {
        var (_, scanId, _, _) = await CreateScanWithScreenshotsAsync();
        var (_, otherId, _, _) = await CreateScanWithScreenshotsAsync();
        Assert.True(evidence.ScanSize(scanId) > 0);

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().DeleteAsync($"/api/scans/{scanId}", withToken: false)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/scans/{scanId}")).StatusCode);

        Assert.Equal(0, evidence.ScanSize(scanId));
        Assert.False(Directory.Exists(Path.Combine(evidence.Root, "scans", scanId.ToString("N"))));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/scans/{scanId}")).StatusCode);

        // Other scans keep theirs.
        Assert.True(evidence.ScanSize(otherId) > 0);
    }

    [Fact]
    public async Task Deleting_a_project_deletes_the_files_of_its_scans()
    {
        var (projectId, scanId, _, _) = await CreateScanWithScreenshotsAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{projectId}")).StatusCode);

        Assert.Equal(0, evidence.ScanSize(scanId));
    }

    /// <summary>A queued scan with one page, an issue with a screenshot, a hidden one without, and a full-page screenshot.</summary>
    private async Task<(Guid ProjectId, Guid ScanId, long PageId, long IssueId)> CreateScanWithScreenshotsAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/" });
        Assert.Equal(HttpStatusCode.Created, queued.StatusCode);
        var scanId = (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var page = new ScanPage { ScanId = scanId, Url = "https://example.com/", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        await db.SaveChangesAsync();

        var issue = new ScanIssue
        {
            ScanId = scanId,
            PageId = page.Id,
            RuleId = "image-alt",
            Impact = "critical",
            Help = "Images must have alternative text",
            Viewports = ["desktop"],
            Selector = "img",
            ScreenshotPath = await evidence.WriteAsync(scanId, page.Id, "0", Image, CancellationToken.None),
        };
        var hidden = new ScanIssue
        {
            ScanId = scanId,
            PageId = page.Id,
            RuleId = "aria-hidden-focus",
            Impact = "serious",
            Help = "ARIA hidden element must not be focusable",
            Viewports = ["desktop"],
            Selector = "div",
            ScreenshotSkip = ScreenshotSkip.Hidden,
        };
        db.ScanIssues.AddRange(issue, hidden);
        page.ScreenshotPath = await evidence.WriteAsync(scanId, page.Id, "page", Image, CancellationToken.None);
        await db.SaveChangesAsync();

        return (projectId, scanId, page.Id, issue.Id);
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Page(long Id, bool HasScreenshot);

    private sealed record Issue(long Id, bool HasScreenshot, string? ScreenshotSkip);

    private sealed record Paged<T>(List<T> Items, int Total);
}
